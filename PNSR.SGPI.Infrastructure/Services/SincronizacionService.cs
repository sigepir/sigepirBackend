using System.Text.Json;
using System.Text.Json.Nodes;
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
    ISeaceClient seaceClient,
    ISiafOgeiViewClient siafOgeiClient,
    ISigaOgeiViewClient sigaOgeiClient,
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

    public async Task<LoteCargaDto> EjecutarSyncAsync(string fuenteCodigo, Stream? csvStream = null, CancellationToken ct = default, string? fileName = null)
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
            IReadOnlyList<MefPresupuestoPayload>? ssiMefRecords = null;
            IReadOnlyList<SigaContratoProcesoPayload>? sigaRecords = null;
            SeaceOeceSyncResult? seaceOeceResult = null;
            if (cod == "SSP")
            {
                // En sincronización explícita (manual por Admin/UPP o ventana programada 06:00/13:20)
                // invalidamos el caché en RAM del cliente SSP para garantizar consulta real en vivo.
                memoryCache.Remove(ExternalServices.Ssp.SspMonitoreoSspClient.CacheKey);
                sspItems = await sspClient.FetchProjectsAsync(null, ct);
                if (sspItems.Count == 0)
                    throw new InvalidOperationException("La fuente oficial SSP no retornó proyectos activos.");
            }
            else if (cod == "SSI_MEF")
            {
                var anio = (short)await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", today.Year, ct);
                var cuis = await db.ProyectoGestiones.AsNoTracking().Where(p => p.Activo).Select(p => p.Cui).Distinct().ToListAsync(ct);
                ssiMefRecords = csvStream is not null
                    ? await mefClient.ParseCsvAsync(csvStream, ct)
                    : await mefClient.FetchFromCkanAsync(cuis, anio, ct);

                if (ssiMefRecords.Count == 0 && cuis.Count > 0)
                    throw new InvalidOperationException("La fuente SSI_MEF no devolvió registros para los proyectos vigentes.");
            }
            else if (cod == "SIAF_OGEI")
            {
                if (!siafOgeiClient.IsEnabled)
                    throw new InvalidOperationException("OgeiDataViews no está habilitado. Configure OgeiDataViews:Enabled=true y ConnectionString en appsettings.");

                var anio = (short)await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", today.Year, ct);
                var cuis = await db.ProyectoGestiones.AsNoTracking().Where(p => p.Activo).Select(p => p.Cui).Distinct().ToListAsync(ct);
                ssiMefRecords = await siafOgeiClient.FetchPresupuestoAsync(cuis, anio, ct);
                if (ssiMefRecords.Count == 0 && cuis.Count > 0)
                    throw new InvalidOperationException("Las vistas SIAF de OGEI no devolvieron registros para la cartera activa.");
            }
            else if (cod == "SIGA_OGEI")
            {
                if (!sigaOgeiClient.IsEnabled)
                    throw new InvalidOperationException("OgeiDataViews no está habilitado. Configure OgeiDataViews:Enabled=true y ConnectionString en appsettings.");

                var anio = (short)await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", today.Year, ct);
                var cuis = await db.ProyectoGestiones.AsNoTracking().Where(p => p.Activo).Select(p => p.Cui).Distinct().ToListAsync(ct);
                sigaRecords = await sigaOgeiClient.FetchContratosProcesosAsync(cuis, anio, ct);
            }
            else if (cod == "SEACE_OECE")
            {
                var proyectosCuis = await db.ProyectoGestiones.AsNoTracking()
                    .Where(p => p.Activo)
                    .Select(p => p.Cui)
                    .Distinct()
                    .ToListAsync(ct);

                var destrabeCuis = await db.DestrabeFichas.AsNoTracking()
                    .Select(f => f.Cui)
                    .Distinct()
                    .ToListAsync(ct);

                var targetCuis = proyectosCuis.Concat(destrabeCuis)
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var lastSuccessfulSha = await db.LotesCarga.AsNoTracking()
                    .Where(l => l.FuenteId == fuente.FuenteId
                        && l.EstadoLote != null && l.EstadoLote.Codigo == "EXITOSO"
                        && l.RegistrosAplicados > 0
                        && l.HashArchivo != null && l.HashArchivo != "")
                    .OrderByDescending(l => l.LoteCargaId)
                    .Select(l => l.HashArchivo)
                    .FirstOrDefaultAsync(ct);

                var lookbackMonths = string.IsNullOrWhiteSpace(lastSuccessfulSha) ? 6 : 2;
                seaceOeceResult = await seaceClient.FetchLatestOecePackagesAsync(
                    targetCuis,
                    lastSuccessfulSha,
                    lookbackMonths,
                    ct);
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
                            var preservedSsiCost = TryReadSsiMefCostoActualizado(existingCache.ContratoJson);
                            existingCache.CostoInversion = preservedSsiCost is > 0m ? preservedSsiCost.Value : item.CostoInversion;
                            existingCache.DeficitEstimado = preservedSsiCost is > 0m
                                ? Math.Max(0m, preservedSsiCost.Value - (TryReadDevengadoAcumulado(item.ContratoJson) ?? TryReadDevengadoAcumulado(existingCache.ContratoJson) ?? 0m))
                                : item.DeficitEstimado;
                            existingCache.AvanceFisicoReal = item.AvanceFisicoReal;
                            existingCache.AvanceFisicoProg = item.AvanceFisicoProg;
                            if (item.RitmoSemanal.HasValue)
                                existingCache.RitmoSemanal = item.RitmoSemanal;
                            existingCache.FechaTerminoVigente = item.FechaTerminoVigente;
                            existingCache.ContratoJson = MergeSspPreservingSeace(item.ContratoJson, existingCache.ContratoJson);
                            existingCache.Latitud = lat ?? existingCache.Latitud;
                            existingCache.Longitud = lng ?? existingCache.Longitud;
                            existingCache.FechaCorte = item.FechaCorte;
                            existingCache.LoteCargaId = lote.LoteCargaId;
                            existingCache.HashRegistro = hash;
                        }

                        var nombreCorto = Trunc(!string.IsNullOrWhiteSpace(item.NombreCorto) ? item.NombreCorto : nombreOficial, 150);
                        var estadoParaCulm = item.EstadoCodigo;
                        if (!string.IsNullOrWhiteSpace(item.ContratoJson)
                            && (item.ContratoJson.Contains("PARALIZ", StringComparison.OrdinalIgnoreCase)
                                || item.ContratoJson.Contains("SUSPEND", StringComparison.OrdinalIgnoreCase)))
                        {
                            try
                            {
                                using var cj = System.Text.Json.JsonDocument.Parse(item.ContratoJson);
                                if (cj.RootElement.TryGetProperty("ssp", out var sspEl)
                                    && sspEl.TryGetProperty("estadoEjecucion", out var estEj)
                                    && estEj.ValueKind == System.Text.Json.JsonValueKind.String)
                                {
                                    estadoParaCulm = $"{item.EstadoCodigo} {estEj.GetString()}";
                                }
                            }
                            catch (System.Text.Json.JsonException) { }
                        }
                        var culminaAnio = ExternalServices.Ssp.SspMonitoreoSspClient.DetermineCulminaAnioVigente(
                            item.EtapaCodigo, estadoParaCulm, item.AvanceFisicoReal, item.AvanceFisicoProg, item.FechaTerminoVigente, today.Year);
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
                    await SyncCartasFianzaFromSspAsync(existingPgs, sspItems!, ct);
                    lote.RegistrosAplicados = applied;
                    lote.EstadoLoteId = estExitoso.EstadoLoteId;
                    memoryCache.Set(SspSyncedCacheKey, true, TimeSpan.FromMinutes(30));
                    memoryCache.Remove(SspBackoffCacheKey);
                }
                else if (cod is "SSI_MEF" or "SIAF_OGEI")
                {
                    var records = ssiMefRecords!;
                    var existingMefByKey = (await db.CacheMefPresupuestos
                        .Where(m => m.FuenteId == fuente.FuenteId)
                        .ToListAsync(ct))
                        .GroupBy(m => $"{m.Cui}|{m.Anio}|{m.Mes}", StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                    lote.RegistrosLeidos = records.Count;
                    foreach (var rec in records)
                    {
                        var hash = VerificationCodeGenerator.ComputeSha256Hex(JsonSerializer.Serialize(rec));
                        var key = $"{rec.Cui}|{rec.Anio}|{rec.Mes}";
                        if (!existingMefByKey.TryGetValue(key, out var existing))
                        {
                            var entity = new CacheMefPresupuesto
                            {
                                Cui = rec.Cui, Anio = rec.Anio, Mes = rec.Mes,
                                Pia = rec.Pia, Pim = rec.Pim, Certificado = rec.Certificado,
                                Comprometido = rec.Comprometido, Devengado = rec.Devengado, Girado = rec.Girado,
                                EstadoSsi = rec.EstadoSsi, FuenteId = fuente.FuenteId,
                                FechaCorte = rec.FechaCorte, LoteCargaId = lote.LoteCargaId, HashRegistro = hash
                            };
                            db.CacheMefPresupuestos.Add(entity);
                            existingMefByKey[key] = entity;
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

                    // Criterio oficial UPP: actualizar CostoInversion canónico desde SSI-MEF (COSTO_ACTUALIZADO)
                    // para toda la cartera, conservando trazabilidad de fuente en ContratoJson.ssiMef.
                    if (cod == "SSI_MEF")
                    {
                        var ssiCostByCui = records
                            .Where(r => r.Mes == 0 && r.CostoActualizadoSsi is > 0m)
                            .GroupBy(r => r.Cui, StringComparer.OrdinalIgnoreCase)
                            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                        if (ssiCostByCui.Count > 0)
                        {
                            var ssiCuis = ssiCostByCui.Keys.ToList();
                            var sspCachesToUpdate = await db.CacheSspProyectos
                                .Where(c => ssiCuis.Contains(c.Cui))
                                .ToListAsync(ct);

                            foreach (var sc in sspCachesToUpdate)
                            {
                                if (!ssiCostByCui.TryGetValue(sc.Cui, out var ssiRec) || ssiRec.CostoActualizadoSsi is not > 0m)
                                    continue;

                                var costoSsi = ssiRec.CostoActualizadoSsi.Value;
                                var devAcum = ssiRec.DevengadoAcumuladoSsi
                                    ?? TryReadDevengadoAcumulado(sc.ContratoJson)
                                    ?? 0m;

                                sc.CostoInversion = costoSsi;
                                sc.DeficitEstimado = Math.Max(0m, costoSsi - devAcum);
                                sc.ContratoJson = MergeSsiMefIntoContratoJson(
                                    sc.ContratoJson,
                                    costoSsi,
                                    ssiRec.DevengadoAcumuladoSsi,
                                    ssiRec.EstadoSsi,
                                    ssiRec.FechaCorte);
                            }
                        }
                    }

                    // Poblar también la serie mensual financiera en [Ext].[CacheCurvaSOficiales]
                    // para alimentar la Curva S de cada proyecto y la tendencia mensual del Tablero Ejecutivo.
                    var annualByCuiAnio = records
                        .Where(r => r.Mes == 0 && r.Pim > 0m)
                        .GroupBy(r => $"{r.Cui}|{r.Anio}", StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                    var monthlyGroups = records
                        .Where(r => r.Mes is >= 1 and <= 12)
                        .GroupBy(r => (r.Cui, r.Anio))
                        .ToList();

                    if (monthlyGroups.Count > 0)
                    {
                        var targetCuis = monthlyGroups.Select(g => g.Key.Cui).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                        var existingCurvas = (await db.CacheCurvaSOficiales
                            .Where(c => targetCuis.Contains(c.Cui))
                            .ToListAsync(ct))
                            .GroupBy(c => $"{c.Cui}|{c.FechaPunto:yyyy-MM-dd}", StringComparer.OrdinalIgnoreCase)
                            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                        var sspByCui = await db.CacheSspProyectos.AsNoTracking()
                            .Where(c => targetCuis.Contains(c.Cui))
                            .ToDictionaryAsync(c => c.Cui, StringComparer.OrdinalIgnoreCase, ct);

                        foreach (var grp in monthlyGroups)
                        {
                            var cui = grp.Key.Cui;
                            var anio = grp.Key.Anio;
                            if (!annualByCuiAnio.TryGetValue($"{cui}|{anio}", out var annual) || annual.Pim <= 0m)
                                continue;

                            var orderedMonths = grp.OrderBy(r => r.Mes).ToList();
                            var ssp = sspByCui.GetValueOrDefault(cui);
                            decimal acumDev = 0m;

                            foreach (var m in orderedMonths)
                            {
                                acumDev += m.Devengado;
                                var lastDay = new DateOnly(anio, m.Mes, DateTime.DaysInMonth(anio, m.Mes));
                                var fechaPunto = lastDay > today ? today : lastDay;
                                var finPct = Math.Round(Math.Clamp((acumDev / annual.Pim) * 100m, 0m, 100m), 2);
                                var isLast = m.Mes == orderedMonths[^1].Mes;
                                decimal progPct = isLast ? (ssp?.AvanceFisicoProg ?? 0m) : 0m;
                                decimal fisPct = isLast ? (ssp?.AvanceFisicoReal ?? 0m) : 0m;
                                var cKey = $"{cui}|{fechaPunto:yyyy-MM-dd}";
                                var cHash = VerificationCodeGenerator.ComputeSha256Hex($"{cui}|{fechaPunto:yyyy-MM-dd}|{finPct}|{cod}");

                                if (!existingCurvas.TryGetValue(cKey, out var existingC))
                                {
                                    var entity = new Domain.Entities.Ext.CacheCurvaSOficial
                                    {
                                        Cui = cui,
                                        FechaPunto = fechaPunto,
                                        ProgramadoPct = progPct,
                                        FisicoPct = fisPct,
                                        FinancieroPct = finPct,
                                        FuenteId = fuente.FuenteId,
                                        FechaCorte = m.FechaCorte,
                                        LoteCargaId = lote.LoteCargaId,
                                        HashRegistro = cHash,
                                    };
                                    db.CacheCurvaSOficiales.Add(entity);
                                    existingCurvas[cKey] = entity;
                                }
                                else
                                {
                                    existingC.FinancieroPct = finPct;
                                    if (isLast && ssp?.AvanceFisicoProg is decimal spProg) existingC.ProgramadoPct = spProg;
                                    if (isLast && ssp?.AvanceFisicoReal is decimal spFis) existingC.FisicoPct = spFis;
                                    existingC.FuenteId = fuente.FuenteId;
                                    existingC.FechaCorte = m.FechaCorte;
                                    existingC.LoteCargaId = lote.LoteCargaId;
                                    existingC.HashRegistro = cHash;
                                }
                            }
                        }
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
                else if (cod == "SEACE_OECE")
                {
                    var res = seaceOeceResult ?? new SeaceOeceSyncResult([], null, 0, 0, "Sin resultado OECE.");
                    lote.HashArchivo = res.CompositeSha;
                    lote.Detalle = res.Resumen;
                    lote.RegistrosLeidos = res.Contratos.Count;

                    var aplicados = 0;
                    if (res.Contratos.Count > 0)
                    {
                        var byCui = res.Contratos
                            .GroupBy(x => x.Cui, StringComparer.OrdinalIgnoreCase)
                            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

                        // 1. Persistir procesos SEACE/OECE en todos los proyectos coincidentes de CacheSspProyectos
                        var caches = await db.CacheSspProyectos
                            .Where(c => byCui.Keys.Contains(c.Cui))
                            .ToListAsync(ct);

                        foreach (var cache in caches)
                        {
                            if (!byCui.TryGetValue(cache.Cui, out var contratos) || contratos.Count == 0) continue;
                            cache.ContratoJson = MergeSeaceIntoContratoJson(cache.ContratoJson, contratos, today, res.FechaPaquete);
                            aplicados += contratos.Count;
                        }

                        // 2. Actualizar también App.DestrabeFichas si el CUI tiene ficha de obra paralizada
                        var fichas = await db.DestrabeFichas
                            .Where(f => byCui.Keys.Contains(f.Cui))
                            .ToListAsync(ct);

                        foreach (var ficha in fichas)
                        {
                            if (!byCui.TryGetValue(ficha.Cui, out var contratos) || contratos.Count == 0) continue;
                            ficha.ProcesoSeleccionJson = JsonSerializer.Serialize(new
                            {
                                fuente = "SEACE_OECE",
                                fechaActualizacion = today.ToString("yyyy-MM-dd"),
                                procesos = contratos
                            });
                            ficha.FechaActualizacion = today;
                        }
                    }

                    lote.RegistrosAplicados = aplicados;
                    lote.EstadoLoteId = estExitoso.EstadoLoteId;
                }
                else if (cod == "SIGA_OGEI")
                {
                    var items = sigaRecords ?? [];
                    lote.RegistrosLeidos = items.Count;
                    var aplicados = 0;

                    if (items.Count > 0)
                    {
                        var byCui = items.GroupBy(x => x.Cui, StringComparer.OrdinalIgnoreCase)
                            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

                        // 1. Persistir contratos/órdenes SIGA en todos los proyectos coincidentes de CacheSspProyectos
                        var caches = await db.CacheSspProyectos
                            .Where(c => byCui.Keys.Contains(c.Cui))
                            .ToListAsync(ct);

                        foreach (var cache in caches)
                        {
                            if (!byCui.TryGetValue(cache.Cui, out var procesos) || procesos.Count == 0) continue;
                            cache.ContratoJson = MergeExternalNodeIntoContratoJson(cache.ContratoJson, "sigaOgei", "SIGA_OGEI", procesos, today);
                            aplicados += procesos.Count;
                        }

                        // 2. Actualizar también App.DestrabeFichas si el CUI tiene ficha de obra paralizada
                        var fichas = await db.DestrabeFichas
                            .Where(f => byCui.Keys.Contains(f.Cui))
                            .ToListAsync(ct);

                        foreach (var ficha in fichas)
                        {
                            if (!byCui.TryGetValue(ficha.Cui, out var procesos) || procesos.Count == 0) continue;
                            ficha.ProcesoSeleccionJson = JsonSerializer.Serialize(new
                            {
                                fuente = "SIGA_OGEI",
                                fechaActualizacion = today.ToString("yyyy-MM-dd"),
                                procesos
                            });
                            ficha.FechaActualizacion = today;
                        }
                    }

                    lote.RegistrosAplicados = aplicados;
                    lote.EstadoLoteId = estExitoso.EstadoLoteId;
                }
                else
                {
                    lote.EstadoLoteId = estExitoso.EstadoLoteId;
                }

                lote.FechaFin = timeProvider.GetUtcNow();
                if (string.IsNullOrWhiteSpace(lote.Detalle))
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

    private async Task SyncCartasFianzaFromSspAsync(
        Dictionary<string, ProyectoGestion> existingPgs,
        IReadOnlyList<SspProjectPayload> sspItems,
        CancellationToken ct)
    {
        var pgWithCf = (await db.CartasFianza.AsNoTracking().Select(c => c.ProyectoGestionId).Distinct().ToListAsync(ct)).ToHashSet();
        var added = 0;

        foreach (var item in sspItems)
        {
            if (string.IsNullOrWhiteSpace(item.ContratoJson)) continue;
            if (!existingPgs.TryGetValue(item.Cui, out var pg) || pg.ProyectoGestionId <= 0) continue;
            if (pgWithCf.Contains(pg.ProyectoGestionId)) continue;

            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(item.ContratoJson);
                if (!doc.RootElement.TryGetProperty("ssp", out var sspEl)
                    || !sspEl.TryGetProperty("cartasFianza", out var cfs)
                    || cfs.ValueKind != System.Text.Json.JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var cf in cfs.EnumerateArray())
                {
                    var venceStr = (cf.TryGetProperty("fechaFin", out var ffEl) ? ffEl.GetString() : null)
                        ?? (cf.TryGetProperty("vence", out var vEl) ? vEl.GetString() : null);
                    if (!DateOnly.TryParse(venceStr, out var vence)) continue;

                    var tipo = (cf.TryGetProperty("tipoCf", out var tcEl) ? tcEl.GetString() : null)
                        ?? (cf.TryGetProperty("tipo", out var tEl) ? tEl.GetString() : null)
                        ?? "Fiel cumplimiento";
                    var origen = (cf.TryGetProperty("origen", out var oEl) ? oEl.GetString() : null)
                        ?? (cf.TryGetProperty("tipoGarantia", out var tgEl) ? tgEl.GetString() : null)
                        ?? "Obra";
                    var banco = (cf.TryGetProperty("entidadFinanciera", out var efEl) ? efEl.GetString() : null)
                        ?? (cf.TryGetProperty("banco", out var bEl) ? bEl.GetString() : null)
                        ?? "—";
                    var monto = cf.TryGetProperty("monto", out var mEl) && mEl.TryGetDecimal(out var dec) ? dec : 0m;

                    db.CartasFianza.Add(new CartaFianza
                    {
                        ProyectoGestionId = pg.ProyectoGestionId,
                        TipoCartaFianza = tipo.Length > 100 ? tipo[..100] : tipo,
                        OrigenGarantia = origen.Length > 50 ? origen[..50] : origen,
                        EmpresaEmisora = banco.Length > 150 ? banco[..150] : banco,
                        Monto = monto,
                        FechaVencimiento = vence,
                    });
                    added++;
                }
                pgWithCf.Add(pg.ProyectoGestionId);
            }
            catch
            {
                // Ignorar JSON malformado en ContratoJson
            }
        }

        if (added > 0)
            await db.SaveChangesAsync(ct);
    }

    private static string MergeSeaceIntoContratoJson<T>(
        string? existingJson,
        IReadOnlyList<T> contratos,
        DateOnly today,
        DateOnly? fechaPaquete = null)
        => MergeExternalNodeIntoContratoJson(existingJson, "seaceOece", "SEACE_OECE", contratos, today, fechaPaquete);

    private static string MergeExternalNodeIntoContratoJson<T>(
        string? existingJson,
        string nodeKey,
        string fuenteCodigo,
        IReadOnlyList<T> procesos,
        DateOnly today,
        DateOnly? fechaPaquete = null)
    {
        JsonObject root;
        try
        {
            root = !string.IsNullOrWhiteSpace(existingJson) && JsonNode.Parse(existingJson) is JsonObject obj
                ? obj
                : new JsonObject();
        }
        catch
        {
            root = new JsonObject();
        }

        root[nodeKey] = JsonSerializer.SerializeToNode(new
        {
            fuente = fuenteCodigo,
            fechaActualizacion = today.ToString("yyyy-MM-dd"),
            fechaPaquete = (fechaPaquete ?? today).ToString("yyyy-MM-dd"),
            procesos
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        return root.ToJsonString();
    }

    private static string? MergeSspPreservingSeace(string? incomingSspJson, string? existingJson)
    {
        if (string.IsNullOrWhiteSpace(incomingSspJson))
            return existingJson;

        if (string.IsNullOrWhiteSpace(existingJson)
            || (!existingJson.Contains("\"seaceOece\"", StringComparison.Ordinal)
                && !existingJson.Contains("\"sigaOgei\"", StringComparison.Ordinal)
                && !existingJson.Contains("\"ssiMef\"", StringComparison.Ordinal)))
        {
            return incomingSspJson;
        }

        try
        {
            if (JsonNode.Parse(existingJson) is JsonObject existingObj
                && JsonNode.Parse(incomingSspJson) is JsonObject incomingObj)
            {
                foreach (var key in new[] { "seaceOece", "sigaOgei", "ssiMef" })
                {
                    if (existingObj.TryGetPropertyValue(key, out var extNode) && extNode is not null)
                        incomingObj[key] = extNode.DeepClone();
                }
                return incomingObj.ToJsonString();
            }
        }
        catch
        {
            // Mantener incomingSspJson si el JSON previo estuviera corrupto
        }

        return incomingSspJson;
    }

    internal static string MergeSsiMefIntoContratoJson(
        string? existingJson,
        decimal costoActualizado,
        decimal? devengadoAcumulado,
        string? estadoSsi,
        DateOnly fechaCorte)
    {
        JsonObject root;
        try
        {
            root = !string.IsNullOrWhiteSpace(existingJson) && JsonNode.Parse(existingJson) is JsonObject parsed
                ? parsed
                : new JsonObject();
        }
        catch
        {
            root = new JsonObject();
        }

        root["ssiMef"] = new JsonObject
        {
            ["fuente"] = "SSI-MEF",
            ["costoActualizado"] = costoActualizado,
            ["devengadoAcumulado"] = devengadoAcumulado,
            ["estadoSsi"] = string.IsNullOrWhiteSpace(estadoSsi) ? "ACTIVO" : estadoSsi.Trim(),
            ["fechaCorte"] = fechaCorte.ToString("yyyy-MM-dd")
        };

        return root.ToJsonString();
    }

    internal static decimal? TryReadSsiMefCostoActualizado(string? contratoJson)
    {
        if (string.IsNullOrWhiteSpace(contratoJson) || !contratoJson.Contains("\"ssiMef\"", StringComparison.Ordinal))
            return null;
        try
        {
            using var doc = JsonDocument.Parse(contratoJson);
            if (doc.RootElement.TryGetProperty("ssiMef", out var ssi)
                && ssi.TryGetProperty("costoActualizado", out var val)
                && val.ValueKind == JsonValueKind.Number
                && val.TryGetDecimal(out var dec)
                && dec > 0m)
            {
                return dec;
            }
        }
        catch { }
        return null;
    }

    private static decimal? TryReadDevengadoAcumulado(string? contratoJson)
    {
        if (string.IsNullOrWhiteSpace(contratoJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(contratoJson);
            if (doc.RootElement.TryGetProperty("ssiMef", out var ssi)
                && ssi.TryGetProperty("devengadoAcumulado", out var ssiDev)
                && ssiDev.ValueKind == JsonValueKind.Number
                && ssiDev.TryGetDecimal(out var d1) && d1 > 0m)
                return d1;
            if (doc.RootElement.TryGetProperty("ssp", out var ssp)
                && ssp.TryGetProperty("devengadoAcumulado", out var sspDev)
                && sspDev.ValueKind == JsonValueKind.Number
                && sspDev.TryGetDecimal(out var d2) && d2 > 0m)
                return d2;
        }
        catch { }
        return null;
    }
}
