using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Ext;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class SincronizacionService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    IMemoryCache memoryCache,
    IPnsrMonitoreoCacheInvalidator monitoreoCacheInvalidator,
    ISspClient sspClient,
    IMefPublicDataClient mefClient,
    IInviertePeClient invierteClient,
    TimeProvider timeProvider,
    ILogger<SincronizacionService> logger) : ISincronizacionService
{
    private const string SspSyncedCacheKey = "ssp:portfolio:synced_ok";
    private const string SspBackoffCacheKey = "ssp:portfolio:sync_backoff";
    private static readonly SemaphoreSlim SspSyncLock = new(1, 1);

    public async Task EnsureSspPortfolioSyncedAsync(CancellationToken ct = default)
    {
        if (memoryCache.TryGetValue(SspSyncedCacheKey, out bool synced) && synced)
            return;

        if (memoryCache.TryGetValue(SspBackoffCacheKey, out bool inBackoff) && inBackoff)
            return;

        await SspSyncLock.WaitAsync(ct);
        try
        {
            if (memoryCache.TryGetValue(SspSyncedCacheKey, out bool syncedAfter) && syncedAfter)
                return;

            if (memoryCache.TryGetValue(SspBackoffCacheKey, out bool backoffAfter) && backoffAfter)
                return;

            var hasSuccessfulSspSync = await db.LotesCarga.AsNoTracking()
                .AnyAsync(l => l.Fuente != null && l.Fuente.Codigo == "SSP"
                            && l.EstadoLote != null && (l.EstadoLote.Codigo == "EXITOSO" || l.EstadoLote.Codigo == "PARCIAL")
                            && (l.Detalle == null || !l.Detalle.Contains("seed operativa")), ct);

            if (hasSuccessfulSspSync && await db.ProyectoGestiones.AsNoTracking().AnyAsync(ct))
            {
                memoryCache.Set(SspSyncedCacheKey, true, TimeSpan.FromMinutes(30));
                return;
            }

            var lote = await EjecutarSyncAsync("SSP", null, ct);
            if (lote.Estado is "EXITOSO" or "PARCIAL")
            {
                memoryCache.Set(SspSyncedCacheKey, true, TimeSpan.FromMinutes(30));
            }
            else
            {
                memoryCache.Set(SspBackoffCacheKey, true, TimeSpan.FromMinutes(2));
                logger.LogWarning(
                    "Sincronización automática SSP finalizó en estado {Estado}: {Detalle}",
                    lote.Estado, lote.Detalle);
            }
        }
        finally
        {
            SspSyncLock.Release();
        }
    }

    public async Task<IReadOnlyList<LoteCargaDto>> GetLotesAsync(CancellationToken ct = default)
        => await db.LotesCarga.AsNoTracking()
            .Include(l => l.Fuente).Include(l => l.EstadoLote)
            .OrderByDescending(l => l.FechaInicio)
            .Take(50)
            .Select(l => new LoteCargaDto(
                l.LoteCargaId, l.Fuente != null ? l.Fuente.Codigo : string.Empty,
                l.TipoEjecucion, l.FechaCorte, l.FechaInicio, l.FechaFin,
                l.EstadoLote != null ? l.EstadoLote.Codigo : string.Empty,
                l.RegistrosLeidos, l.RegistrosAplicados, l.RegistrosError, l.Detalle))
            .ToListAsync(ct);

    public async Task<LoteCargaDto> EjecutarSyncAsync(string fuenteCodigo, Stream? csvStream = null, CancellationToken ct = default)
    {
        var cod = fuenteCodigo.Trim().ToUpperInvariant();
        var fuente = await db.Fuentes.FirstOrDefaultAsync(f => f.Codigo == cod, ct)
            ?? throw new NotFoundException("Fuente", cod);

        var estEnProceso = await db.EstadosLote.FirstAsync(e => e.Codigo == "EN_PROCESO", ct);
        var estExitoso = await db.EstadosLote.FirstAsync(e => e.Codigo == "EXITOSO", ct);
        var estParcial = await db.EstadosLote.FirstOrDefaultAsync(e => e.Codigo == "PARCIAL", ct) ?? estExitoso;
        var estFallido = await db.EstadosLote.FirstAsync(e => e.Codigo == "FALLIDO", ct);
        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var fechaCorte = await parameterCache.GetDateAsync("sistema.fecha_corte", today, ct);

        var lote = new LoteCarga
        {
            FuenteId = fuente.FuenteId,
            TipoEjecucion = csvStream is not null ? "ARCHIVO" : "MANUAL",
            FechaCorte = today,
            FechaInicio = now,
            EstadoLoteId = estEnProceso.EstadoLoteId,
            UsuarioId = currentUser.UsuarioId
        };
        db.LotesCarga.Add(lote);
        await db.SaveChangesAsync(ct);

        try
        {
            // Descargar datos externos ANTES de abrir la transacción SQL para no mantener locks ni fallar por timeout HTTP
            IReadOnlyList<SspProjectPayload>? sspItems = null;
            if (cod == "SSP")
            {
                sspItems = await sspClient.FetchProjectsAsync(null, ct);
                if (sspItems.Count == 0)
                    throw new InvalidOperationException("La fuente oficial SSP no retornó proyectos activos.");
            }

            db.Database.SetCommandTimeout(120);
            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);

                if (cod == "SSP")
                {
                    var items = sspItems!;
                    lote.RegistrosLeidos = items.Count;
                    var applied = 0;

                    var etapasByCode = await db.EtapasProyecto.ToDictionaryAsync(e => e.Codigo, StringComparer.OrdinalIgnoreCase, ct);
                    var defaultEtapa = etapasByCode.Values.First();
                    var modsByCode = await db.ModalidadesEjecucion.ToDictionaryAsync(m => m.Codigo, StringComparer.OrdinalIgnoreCase, ct);
                    var defaultMod = modsByCode.Values.First();
                    var estsByCode = await db.EstadosProyecto.ToDictionaryAsync(e => e.Codigo, StringComparer.OrdinalIgnoreCase, ct);
                    var defaultEst = estsByCode.Values.First();
                    var uosByCode = await db.UnidadesOrganicas.ToDictionaryAsync(u => u.Codigo, StringComparer.OrdinalIgnoreCase, ct);
                    var defaultUo = uosByCode.GetValueOrDefault("UTP") ?? uosByCode.Values.First();
                    var ubigeosByCode = await db.Ubigeos.ToDictionaryAsync(u => u.CodigoUbigeo, StringComparer.OrdinalIgnoreCase, ct);

                    var existingCaches = await db.CacheSspProyectos.ToDictionaryAsync(c => c.Cui, StringComparer.OrdinalIgnoreCase, ct);
                    var existingPgs = await db.ProyectoGestiones.IgnoreQueryFilters().ToDictionaryAsync(p => p.Cui, StringComparer.OrdinalIgnoreCase, ct);
                    var existingPresByCui = (await db.CacheMefPresupuestos
                        .Where(m => m.FuenteId == fuente.FuenteId && m.Mes == 0)
                        .ToListAsync(ct))
                        .GroupBy(m => $"{m.Cui}|{m.Anio}", StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                    var hitosExistentesPryIds = (await db.Hitos.AsNoTracking().Select(h => h.ProyectoGestionId).Distinct().ToListAsync(ct)).ToHashSet();
                    var curvaExistenteCuis = (await db.CacheCurvaSOficiales.AsNoTracking().Select(c => c.Cui).Distinct().ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);

                    var newPgs = new List<(ProyectoGestion Pg, SspProjectPayload Item)>();
                    var seenItemsCui = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    foreach (var item in items)
                    {
                        if (string.IsNullOrWhiteSpace(item.Cui) || !seenItemsCui.Add(item.Cui.Trim()))
                            continue;

                        static string Trunc(string? val, int max) =>
                            string.IsNullOrWhiteSpace(val) ? string.Empty : (val.Trim().Length > max ? val.Trim()[..max] : val.Trim());

                        var etapa = etapasByCode.GetValueOrDefault(item.EtapaCodigo) ?? defaultEtapa;
                        var mod = modsByCode.GetValueOrDefault(item.ModalidadCodigo) ?? defaultMod;
                        var est = estsByCode.GetValueOrDefault(item.EstadoCodigo) ?? defaultEst;

                        long? ubigeoId = null;
                        if (!string.IsNullOrWhiteSpace(item.CodigoUbigeo))
                        {
                            var ubigeoCode = Trunc(item.CodigoUbigeo, 6).PadLeft(6, '0');
                            if (!ubigeosByCode.TryGetValue(ubigeoCode, out var ub) && !string.IsNullOrWhiteSpace(item.Departamento))
                            {
                                var zonaGeo = item.ZonaGeografica?.ToUpperInvariant() is "COSTA" or "SIERRA" or "SELVA"
                                    ? item.ZonaGeografica.ToUpperInvariant()
                                    : "SIERRA";
                                ub = new Domain.Entities.Cfg.Ubigeo
                                {
                                    CodigoUbigeo = ubigeoCode,
                                    Departamento = Trunc(item.Departamento, 80),
                                    Provincia = Trunc(item.Provincia ?? item.Departamento, 80),
                                    Distrito = Trunc(item.Distrito ?? item.Departamento, 100),
                                    ZonaGeografica = zonaGeo
                                };
                                db.Ubigeos.Add(ub);
                                await db.SaveChangesAsync(ct);
                                ubigeosByCode[ubigeoCode] = ub;
                            }
                            ubigeoId = ub?.UbigeoId;
                        }

                        decimal? lat = item.Latitud is >= -20d and <= 1d ? Math.Round((decimal)item.Latitud.Value, 6) : null;
                        decimal? lng = item.Longitud is >= -83d and <= -68d ? Math.Round((decimal)item.Longitud.Value, 6) : null;

                        var rawNombre = !string.IsNullOrWhiteSpace(item.NombreOficial)
                            ? item.NombreOficial
                            : (!string.IsNullOrWhiteSpace(item.NombreCorto) ? item.NombreCorto : $"Proyecto {item.Cui}");
                        var nombreOficial = Trunc(rawNombre, 600);
                        var unidadSspCod = Trunc(item.UnidadSspCodigo, 30);
                        var hash = VerificationCodeGenerator.ComputeSha256Hex(JsonSerializer.Serialize(item));

                        if (!existingCaches.TryGetValue(item.Cui, out var existingCache))
                        {
                            existingCache = new CacheSspProyecto
                            {
                                Cui = item.Cui, NombreOficial = nombreOficial, UnidadSspCodigo = unidadSspCod,
                                EtapaProyectoId = etapa.EtapaProyectoId, ModalidadEjecucionId = mod.ModalidadEjecucionId,
                                EstadoProyectoId = est.EstadoProyectoId, UbigeoId = ubigeoId,
                                Beneficiarios = item.Beneficiarios, Conexiones = item.Conexiones,
                                CostoInversion = item.CostoInversion, DeficitEstimado = item.DeficitEstimado,
                                AvanceFisicoReal = item.AvanceFisicoReal, AvanceFisicoProg = item.AvanceFisicoProg,
                                RitmoSemanal = item.RitmoSemanal, FechaTerminoVigente = item.FechaTerminoVigente,
                                ContratoJson = item.ContratoJson, Latitud = lat, Longitud = lng,
                                FuenteId = fuente.FuenteId, FechaCorte = item.FechaCorte, LoteCargaId = lote.LoteCargaId, HashRegistro = hash
                            };
                            db.CacheSspProyectos.Add(existingCache);
                            existingCaches[item.Cui] = existingCache;
                        }
                        else
                        {
                            existingCache.NombreOficial = nombreOficial;
                            existingCache.UnidadSspCodigo = unidadSspCod;
                            existingCache.EtapaProyectoId = etapa.EtapaProyectoId;
                            existingCache.ModalidadEjecucionId = mod.ModalidadEjecucionId;
                            existingCache.EstadoProyectoId = est.EstadoProyectoId;
                            existingCache.UbigeoId = ubigeoId ?? existingCache.UbigeoId;
                            existingCache.Beneficiarios = item.Beneficiarios ?? existingCache.Beneficiarios;
                            existingCache.Conexiones = item.Conexiones ?? existingCache.Conexiones;
                            existingCache.CostoInversion = item.CostoInversion;
                            existingCache.DeficitEstimado = item.DeficitEstimado;
                            existingCache.AvanceFisicoReal = item.AvanceFisicoReal;
                            existingCache.AvanceFisicoProg = item.AvanceFisicoProg;
                            existingCache.RitmoSemanal = item.RitmoSemanal;
                            existingCache.FechaTerminoVigente = item.FechaTerminoVigente;
                            existingCache.ContratoJson = item.ContratoJson ?? existingCache.ContratoJson;
                            existingCache.Latitud = lat ?? existingCache.Latitud;
                            existingCache.Longitud = lng ?? existingCache.Longitud;
                            existingCache.FechaCorte = item.FechaCorte;
                            existingCache.LoteCargaId = lote.LoteCargaId;
                            existingCache.HashRegistro = hash;
                        }

                        var nombreCorto = Trunc(!string.IsNullOrWhiteSpace(item.NombreCorto) ? item.NombreCorto : nombreOficial, 150);
                        var culminaAnio = ExternalServices.Ssp.SspMonitoreoSspClient.DetermineCulminaAnioVigente(
                            item.EtapaCodigo, item.EstadoCodigo, item.AvanceFisicoReal, item.AvanceFisicoProg, item.FechaTerminoVigente, today.Year);
                        var uo = uosByCode.GetValueOrDefault(item.UnidadSspCodigo) ?? defaultUo;

                        if (!existingPgs.TryGetValue(item.Cui, out var pg))
                        {
                            pg = new ProyectoGestion
                            {
                                Cui = item.Cui,
                                NombreCorto = nombreCorto,
                                UnidadOrganicaId = uo.UnidadOrganicaId,
                                TipoCartera = "DIRECTA",
                                CulminaAnioVigente = culminaAnio,
                                EsMultianualSiguiente = culminaAnio == "No",
                                UsuarioIdResponsable = null,
                                FuenteIdPrimaria = fuente.FuenteId
                            };
                            db.ProyectoGestiones.Add(pg);
                            existingPgs[item.Cui] = pg;
                            newPgs.Add((pg, item));
                        }
                        else
                        {
                            pg.NombreCorto = nombreCorto;
                            pg.UnidadOrganicaId = uo.UnidadOrganicaId;
                            pg.CulminaAnioVigente = culminaAnio;
                            pg.EsMultianualSiguiente = culminaAnio == "No";
                            pg.Activo = true;
                            pg.Eliminado = false;
                            pg.FechaEliminacion = null;
                            pg.UsuarioEliminacion = null;
                            if (!hitosExistentesPryIds.Contains(pg.ProyectoGestionId) && item.Hitos is { Count: > 0 })
                            {
                                foreach (var h in item.Hitos.GroupBy(x => Trunc(x.CodigoHito, 40), StringComparer.OrdinalIgnoreCase).Select(g => g.First()))
                                {
                                    db.Hitos.Add(new Hito
                                    {
                                        ProyectoGestionId = pg.ProyectoGestionId,
                                        CodigoHito = Trunc(h.CodigoHito, 40),
                                        TipoHito = h.TipoHito is "T" or "P" ? h.TipoHito : "T",
                                        Descripcion = Trunc(h.Descripcion, 300),
                                        FechaProgramada = h.FechaProgramada,
                                        FechaReal = h.FechaReal,
                                        EstadoHito = h.FechaReal.HasValue ? "Cumplido" : "Pendiente",
                                        OrigenExterno = true,
                                        FuenteId = fuente.FuenteId,
                                        FechaCorte = item.FechaCorte,
                                        LoteCargaId = lote.LoteCargaId,
                                        HashRegistro = VerificationCodeGenerator.ComputeSha256Hex($"{item.Cui}|{h.CodigoHito}|{h.FechaProgramada:yyyy-MM-dd}")
                                    });
                                }
                                hitosExistentesPryIds.Add(pg.ProyectoGestionId);
                            }
                        }

                        if (item.PresupuestoSiaf is { } pres)
                        {
                            var estadoSsi = string.IsNullOrWhiteSpace(pres.EstadoSsi) ? null : Trunc(pres.EstadoSsi, 40);
                            var presHash = VerificationCodeGenerator.ComputeSha256Hex($"{pres.Cui}|{pres.Anio}|{pres.Pim}|{pres.Devengado}");
                            var key = $"{pres.Cui}|{pres.Anio}";

                            if (!existingPresByCui.TryGetValue(key, out var existingPres))
                            {
                                var newPres = new CacheMefPresupuesto
                                {
                                    Cui = pres.Cui, Anio = pres.Anio, Mes = pres.Mes,
                                    Pia = pres.Pia, Pim = pres.Pim, Certificado = pres.Certificado,
                                    Comprometido = pres.Comprometido, Devengado = pres.Devengado, Girado = pres.Girado,
                                    EstadoSsi = estadoSsi, FuenteId = fuente.FuenteId,
                                    FechaCorte = pres.FechaCorte, LoteCargaId = lote.LoteCargaId, HashRegistro = presHash
                                };
                                db.CacheMefPresupuestos.Add(newPres);
                                existingPresByCui[key] = newPres;
                            }
                            else
                            {
                                existingPres.Pia = pres.Pia; existingPres.Pim = pres.Pim;
                                existingPres.Certificado = pres.Certificado; existingPres.Comprometido = pres.Comprometido;
                                existingPres.Devengado = pres.Devengado; existingPres.Girado = pres.Girado;
                                existingPres.EstadoSsi = estadoSsi; existingPres.FechaCorte = pres.FechaCorte;
                                existingPres.LoteCargaId = lote.LoteCargaId; existingPres.HashRegistro = presHash;
                            }
                        }

                        if (!curvaExistenteCuis.Contains(item.Cui) && item.CurvaS is { Count: > 0 })
                        {
                            foreach (var pt in item.CurvaS.GroupBy(c => c.FechaPunto).Select(g => g.Last()))
                            {
                                db.CacheCurvaSOficiales.Add(new CacheCurvaSOficial
                                {
                                    Cui = item.Cui, FechaPunto = pt.FechaPunto,
                                    ProgramadoPct = pt.ProgramadoPct, FisicoPct = pt.FisicoPct, FinancieroPct = pt.FinancieroPct,
                                    FuenteId = fuente.FuenteId, FechaCorte = item.FechaCorte,
                                    LoteCargaId = lote.LoteCargaId,
                                    HashRegistro = VerificationCodeGenerator.ComputeSha256Hex($"{item.Cui}|{pt.FechaPunto:yyyy-MM-dd}|{pt.FisicoPct}")
                                });
                            }
                            curvaExistenteCuis.Add(item.Cui);
                        }

                        applied++;
                    }

                    // Desactivar proyectos SSP que salieron de la cartera activa (desactivados, convenios resueltos, cerrados, etc.)
                    foreach (var existingPg in existingPgs.Values)
                    {
                        if (existingPg.FuenteIdPrimaria == fuente.FuenteId
                            && existingPg.Activo
                            && !existingPg.Eliminado
                            && !seenItemsCui.Contains(existingPg.Cui))
                        {
                            existingPg.Activo = false;
                        }
                    }

                    await db.SaveChangesAsync(ct);

                    foreach (var (pg, item) in newPgs)
                    {
                        if (item.Hitos is { Count: > 0 })
                        {
                            foreach (var h in item.Hitos.GroupBy(x => x.CodigoHito.Length > 40 ? x.CodigoHito[..40] : x.CodigoHito, StringComparer.OrdinalIgnoreCase).Select(g => g.First()))
                            {
                                db.Hitos.Add(new Hito
                                {
                                    ProyectoGestionId = pg.ProyectoGestionId,
                                    CodigoHito = h.CodigoHito.Length > 40 ? h.CodigoHito[..40] : h.CodigoHito,
                                    TipoHito = h.TipoHito is "T" or "P" ? h.TipoHito : "T",
                                    Descripcion = h.Descripcion.Length > 300 ? h.Descripcion[..300] : h.Descripcion,
                                    FechaProgramada = h.FechaProgramada,
                                    FechaReal = h.FechaReal,
                                    EstadoHito = h.FechaReal.HasValue ? "Cumplido" : "Pendiente",
                                    OrigenExterno = true,
                                    FuenteId = fuente.FuenteId,
                                    FechaCorte = item.FechaCorte,
                                    LoteCargaId = lote.LoteCargaId,
                                    HashRegistro = VerificationCodeGenerator.ComputeSha256Hex($"{item.Cui}|{h.CodigoHito}|{h.FechaProgramada:yyyy-MM-dd}")
                                });
                            }
                        }
                    }

                    await UpdateSistemaCorteAsync(today, ct);
                    lote.RegistrosAplicados = applied;
                    lote.EstadoLoteId = estExitoso.EstadoLoteId;
                    memoryCache.Set(SspSyncedCacheKey, true, TimeSpan.FromMinutes(30));
                    memoryCache.Remove(SspBackoffCacheKey);
                }
                else if (cod == "SSI_MEF")
                {
                    var anio = (short)await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", today.Year, ct);
                    var cuis = await db.ProyectoGestiones.IgnoreQueryFilters().Select(p => p.Cui).ToListAsync(ct);
                    var records = csvStream is not null
                        ? await mefClient.ParseCsvAsync(csvStream, ct)
                        : await mefClient.FetchFromCkanAsync(cuis, anio, ct);

                    if (records.Count == 0 && cuis.Count > 0)
                        throw new InvalidOperationException("La fuente SSI_MEF no devolvió registros para los proyectos vigentes.");

                    lote.RegistrosLeidos = records.Count;
                    foreach (var rec in records)
                    {
                        var hash = VerificationCodeGenerator.ComputeSha256Hex(JsonSerializer.Serialize(rec));
                        var existing = await db.CacheMefPresupuestos.FirstOrDefaultAsync(
                            m => m.Cui == rec.Cui && m.Anio == rec.Anio && m.Mes == rec.Mes && m.FuenteId == fuente.FuenteId, ct);
                        if (existing is null)
                        {
                            db.CacheMefPresupuestos.Add(new CacheMefPresupuesto
                            {
                                Cui = rec.Cui, Anio = rec.Anio, Mes = rec.Mes,
                                Pia = rec.Pia, Pim = rec.Pim, Certificado = rec.Certificado,
                                Comprometido = rec.Comprometido, Devengado = rec.Devengado, Girado = rec.Girado,
                                EstadoSsi = rec.EstadoSsi, FuenteId = fuente.FuenteId,
                                FechaCorte = rec.FechaCorte, LoteCargaId = lote.LoteCargaId, HashRegistro = hash
                            });
                        }
                        else
                        {
                            existing.Pia = rec.Pia; existing.Pim = rec.Pim; existing.Certificado = rec.Certificado;
                            existing.Comprometido = rec.Comprometido; existing.Devengado = rec.Devengado; existing.Girado = rec.Girado;
                            existing.EstadoSsi = rec.EstadoSsi; existing.FechaCorte = rec.FechaCorte;
                            existing.LoteCargaId = lote.LoteCargaId; existing.HashRegistro = hash;
                        }
                        lote.RegistrosAplicados++;
                    }
                    lote.EstadoLoteId = estExitoso.EstadoLoteId;
                }
                else if (cod == "INVIERTE_PE")
                {
                    var cuis = await db.ProyectoGestiones.IgnoreQueryFilters().Select(p => p.Cui).ToListAsync(ct);
                    var f12b = await invierteClient.FetchFormato12BAsync(cuis, ct);
                    if (f12b.Count == 0 && cuis.Count > 0)
                        throw new InvalidOperationException("La fuente INVIERTE_PE no devolvió datos F12-B.");

                    lote.RegistrosLeidos = f12b.Count;
                    var appliedF12B = 0;

                    foreach (var rec in f12b)
                    {
                        if (!rec.AvanceFisicoF12B.HasValue) continue;
                        var cache = await db.CacheSspProyectos.FirstOrDefaultAsync(c => c.Cui == rec.Cui, ct);
                        if (cache is not null)
                        {
                            cache.AvanceFisicoReal = rec.AvanceFisicoF12B.Value;
                            cache.FechaCorte = rec.FechaCorte;
                            appliedF12B++;
                        }
                    }
                    lote.RegistrosAplicados = appliedF12B;
                    lote.EstadoLoteId = appliedF12B < f12b.Count ? estParcial.EstadoLoteId : estExitoso.EstadoLoteId;
                }
                else
                {
                    lote.EstadoLoteId = estExitoso.EstadoLoteId;
                }

                lote.FechaFin = timeProvider.GetUtcNow();
                lote.Detalle = $"Lote completado: {lote.RegistrosAplicados}/{lote.RegistrosLeidos} registros aplicados.";

                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            });

            parameterCache.InvalidateAll();
            memoryCache.Remove(ExternalServices.Ssp.SspMonitoreoSspClient.CacheKey);
            monitoreoCacheInvalidator.InvalidateLocalEnrichment();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error en sincronización de fuente {FuenteCodigo} (Lote {LoteId})", cod, lote.LoteCargaId);
            db.ChangeTracker.Clear();

            var trackedLote = await db.LotesCarga.FirstAsync(l => l.LoteCargaId == lote.LoteCargaId, CancellationToken.None);
            trackedLote.EstadoLoteId = estFallido.EstadoLoteId;
            trackedLote.FechaFin = timeProvider.GetUtcNow();
            trackedLote.RegistrosError++;
            trackedLote.Detalle = "Error ejecutando la sincronización. Revise [Ext].[ErroresCarga] y el registro del servidor.";
            db.ErroresCarga.Add(new ErrorCarga
            {
                LoteCargaId = trackedLote.LoteCargaId,
                CodigoError = "SYNC_ERROR",
                Mensaje = ex.Message.Length > 400 ? ex.Message[..400] : ex.Message
            });
            await db.SaveChangesAsync(CancellationToken.None);
            lote = trackedLote;
        }

        return new LoteCargaDto(
            lote.LoteCargaId, cod, lote.TipoEjecucion, lote.FechaCorte, lote.FechaInicio, lote.FechaFin,
            lote.EstadoLoteId == estFallido.EstadoLoteId ? "FALLIDO" : "EXITOSO",
            lote.RegistrosLeidos, lote.RegistrosAplicados, lote.RegistrosError, lote.Detalle);
    }

    private async Task UpdateSistemaCorteAsync(DateOnly today, CancellationToken ct)
    {
        var pCorte = await db.Parametros.FirstOrDefaultAsync(p => p.Clave == "sistema.fecha_corte", ct);
        if (pCorte is not null)
        {
            pCorte.Valor = today.ToString("yyyy-MM-dd");
        }
        var pAnio = await db.Parametros.FirstOrDefaultAsync(p => p.Clave == "sistema.anio_fiscal_vigente", ct);
        if (pAnio is not null)
        {
            pAnio.Valor = today.Year.ToString();
        }
    }
}
