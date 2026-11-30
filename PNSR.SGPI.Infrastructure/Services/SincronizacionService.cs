using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Domain.Entities.Ext;
using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class SincronizacionService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    ISspClient sspClient,
    IMefPublicDataClient mefClient,
    IInviertePeClient invierteClient,
    TimeProvider timeProvider) : ISincronizacionService
{
    public async Task<IReadOnlyList<LoteCargaDto>> GetLotesAsync(CancellationToken ct = default)
        => await db.LotesCarga.AsNoTracking()
            .Include(l => l.Fuente).Include(l => l.EstadoLote)
            .OrderByDescending(l => l.IniciadoEn)
            .Take(50)
            .Select(l => new LoteCargaDto(
                l.LoteCargaId, l.Fuente != null ? l.Fuente.Codigo : string.Empty,
                l.TipoEjecucion, l.FechaCorte, l.IniciadoEn, l.FinalizadoEn,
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
        var estFallido = await db.EstadosLote.FirstAsync(e => e.Codigo == "FALLIDO", ct);
        var now = timeProvider.GetUtcNow();
        var fechaCorte = await parameterCache.GetDateAsync("sistema.fecha_corte", DateOnly.FromDateTime(now.UtcDateTime), ct);

        var lote = new LoteCarga
        {
            FuenteId = fuente.FuenteId,
            TipoEjecucion = csvStream is not null ? "ARCHIVO" : "MANUAL",
            FechaCorte = fechaCorte,
            IniciadoEn = now,
            EstadoLoteId = estEnProceso.EstadoLoteId,
            UsuarioId = currentUser.UsuarioId
        };
        db.LotesCarga.Add(lote);
        await db.SaveChangesAsync(ct);

        try
        {
            if (cod == "SSP")
            {
                var items = await sspClient.FetchProjectsAsync(null, ct);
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
                var fuenteMef = await db.Fuentes.FirstOrDefaultAsync(f => f.Codigo == "SSI_MEF", ct) ?? fuente;

                var registradoresPorUo = (await db.Usuarios.AsNoTracking()
                    .Where(u => u.Activo && !u.EsValidador)
                    .ToListAsync(ct))
                    .GroupBy(u => u.UnidadOrganicaId)
                    .ToDictionary(g => g.Key, g => g.OrderBy(u => u.UsuarioId).Select(u => u.UsuarioId).ToList());

                foreach (var item in items)
                {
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

                    var nombreOficial = Trunc(item.NombreOficial, 600);
                    var unidadSspCod = Trunc(item.UnidadSspCodigo, 30);
                    var hash = VerificationCodeGenerator.ComputeSha256Hex(JsonSerializer.Serialize(item));
                    var existingCache = await db.CacheSspProyectos.FirstOrDefaultAsync(c => c.Cui == item.Cui, ct);
                    if (existingCache is null)
                    {
                        db.CacheSspProyectos.Add(new CacheSspProyecto
                        {
                            Cui = item.Cui, NombreOficial = nombreOficial, UnidadSspCodigo = unidadSspCod,
                            EtapaProyectoId = etapa.EtapaProyectoId, ModalidadEjecucionId = mod.ModalidadEjecucionId,
                            EstadoProyectoId = est.EstadoProyectoId, UbigeoId = ubigeoId,
                            Beneficiarios = item.Beneficiarios, Conexiones = item.Conexiones,
                            CostoInversion = item.CostoInversion, DeficitEstimado = item.DeficitEstimado,
                            AvanceFisicoReal = item.AvanceFisicoReal, AvanceFisicoProg = item.AvanceFisicoProg,
                            RitmoSemanal = item.RitmoSemanal, FechaTerminoVigente = item.FechaTerminoVigente,
                            ContratoJson = item.ContratoJson, FuenteId = fuente.FuenteId,
                            FechaCorte = item.FechaCorte, LoteCargaId = lote.LoteCargaId, HashRegistro = hash
                        });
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
                        existingCache.FechaCorte = item.FechaCorte;
                        existingCache.LoteCargaId = lote.LoteCargaId;
                        existingCache.HashRegistro = hash;
                    }
                    await db.SaveChangesAsync(ct);

                    var cortoRaw = !string.IsNullOrWhiteSpace(item.NombreCorto) ? item.NombreCorto : nombreOficial;
                    var nombreCorto = Trunc(cortoRaw, 80);
                    var culminaAnio = ExternalServices.OgeiArcGisSspClient.DetermineCulminaAnioVigente(
                        item.EtapaCodigo, item.EstadoCodigo, item.AvanceFisicoReal, item.AvanceFisicoProg, item.FechaTerminoVigente, fechaCorte.Year);

                    var pg = await db.ProyectoGestiones.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Cui == item.Cui, ct);
                    var uo = uosByCode.GetValueOrDefault(item.UnidadSspCodigo) ?? defaultUo;
                    long? respUserId = null;
                    if (registradoresPorUo.TryGetValue(uo.UnidadOrganicaId, out var regIds) && regIds.Count > 0)
                    {
                        var idx = Math.Abs(item.Cui.GetHashCode(StringComparison.Ordinal)) % regIds.Count;
                        respUserId = regIds[idx];
                    }

                    if (pg is null)
                    {
                        pg = new ProyectoGestion
                        {
                            Cui = item.Cui,
                            NombreCorto = nombreCorto,
                            UnidadOrganicaId = uo.UnidadOrganicaId,
                            TipoCartera = "DIRECTA",
                            CulminaAnioVigente = culminaAnio,
                            EsMultianualSiguiente = culminaAnio == "No",
                            UsuarioIdResponsable = respUserId,
                            FuenteIdPrimaria = fuente.FuenteId
                        };
                        db.ProyectoGestiones.Add(pg);
                        await db.SaveChangesAsync(ct);
                    }
                    else
                    {
                        pg.NombreCorto = nombreCorto;
                        pg.UnidadOrganicaId = uo.UnidadOrganicaId;
                        pg.CulminaAnioVigente = culminaAnio;
                        pg.EsMultianualSiguiente = culminaAnio == "No";
                        pg.UsuarioIdResponsable ??= respUserId;
                        pg.Activo = true;
                        pg.Eliminado = false;
                        pg.FechaEliminacion = null;
                        pg.UsuarioEliminacion = null;
                        await db.SaveChangesAsync(ct);
                    }

                    // Sincronizar Presupuesto SIAF real provisto por la capa OGEI-MVCS
                    if (item.PresupuestoSiaf is { } pres)
                    {
                        var estadoSsi = string.IsNullOrWhiteSpace(pres.EstadoSsi) ? null : Trunc(pres.EstadoSsi, 40);
                        var presHash = VerificationCodeGenerator.ComputeSha256Hex($"{pres.Cui}|{pres.Anio}|{pres.Pim}|{pres.Devengado}");
                        var existingPres = await db.CacheMefPresupuestos.FirstOrDefaultAsync(
                            m => m.Cui == pres.Cui && m.Anio == pres.Anio && m.Mes == pres.Mes && m.FuenteId == fuenteMef.FuenteId, ct);

                        if (existingPres is null)
                        {
                            db.CacheMefPresupuestos.Add(new CacheMefPresupuesto
                            {
                                Cui = pres.Cui, Anio = pres.Anio, Mes = pres.Mes,
                                Pia = pres.Pia, Pim = pres.Pim, Certificado = pres.Certificado,
                                Comprometido = pres.Comprometido, Devengado = pres.Devengado, Girado = pres.Girado,
                                EstadoSsi = estadoSsi, FuenteId = fuenteMef.FuenteId,
                                FechaCorte = pres.FechaCorte, LoteCargaId = lote.LoteCargaId, HashRegistro = presHash
                            });
                        }
                        else
                        {
                            existingPres.Pia = pres.Pia; existingPres.Pim = pres.Pim; existingPres.Certificado = pres.Certificado;
                            existingPres.Comprometido = pres.Comprometido; existingPres.Devengado = pres.Devengado; existingPres.Girado = pres.Girado;
                            existingPres.EstadoSsi = estadoSsi; existingPres.FechaCorte = pres.FechaCorte;
                            existingPres.LoteCargaId = lote.LoteCargaId; existingPres.HashRegistro = presHash;
                        }
                    }

                    // Sincronizar Hitos completados en backend si el proyecto aÃºn no tiene hitos registrados
                    if (item.Hitos is { Count: > 0 } && !await db.Hitos.AnyAsync(h => h.ProyectoGestionId == pg.ProyectoGestionId, ct))
                    {
                        foreach (var h in item.Hitos)
                        {
                            var estadoHito = h.FechaReal.HasValue ? "Cumplido" : "Pendiente";
                            db.Hitos.Add(new Hito
                            {
                                ProyectoGestionId = pg.ProyectoGestionId,
                                CodigoHito = Trunc(h.CodigoHito, 40),
                                TipoHito = h.TipoHito is "T" or "P" ? h.TipoHito : "T",
                                Descripcion = Trunc(h.Descripcion, 300),
                                FechaProgramada = h.FechaProgramada,
                                FechaReal = h.FechaReal,
                                EstadoHito = estadoHito,
                                OrigenExterno = true,
                                FuenteId = fuente.FuenteId,
                                FechaCorte = item.FechaCorte,
                                LoteCargaId = lote.LoteCargaId,
                                HashRegistro = VerificationCodeGenerator.ComputeSha256Hex($"{item.Cui}|{h.CodigoHito}|{h.FechaProgramada:yyyy-MM-dd}")
                            });
                        }
                    }

                    // Sincronizar Curva S oficial completada en backend
                    if (item.CurvaS is { Count: > 0 } && !await db.CacheCurvaSOficiales.AnyAsync(c => c.Cui == item.Cui, ct))
                    {
                        foreach (var pt in item.CurvaS)
                        {
                            db.CacheCurvaSOficiales.Add(new CacheCurvaSOficial
                            {
                                Cui = item.Cui,
                                FechaPunto = pt.FechaPunto,
                                ProgramadoPct = pt.ProgramadoPct,
                                FisicoPct = pt.FisicoPct,
                                FinancieroPct = pt.FinancieroPct,
                                FuenteId = fuente.FuenteId,
                                FechaCorte = item.FechaCorte,
                                LoteCargaId = lote.LoteCargaId,
                                HashRegistro = VerificationCodeGenerator.ComputeSha256Hex($"{item.Cui}|{pt.FechaPunto:yyyy-MM-dd}|{pt.FisicoPct}")
                            });
                        }
                    }

                    await db.SaveChangesAsync(ct);
                    applied++;
                }

                lote.RegistrosAplicados = applied;
            }
            else if (cod == "SSI_MEF")
            {
                var anio = (short)await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", 2026, ct);
                var cuis = await db.ProyectoGestiones.IgnoreQueryFilters().Select(p => p.Cui).ToListAsync(ct);
                var records = csvStream is not null
                    ? await mefClient.ParseCsvAsync(csvStream, ct)
                    : await mefClient.FetchFromCkanAsync(cuis, anio, ct);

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
            }
            else if (cod == "INVIERTE_PE")
            {
                var cuis = await db.ProyectoGestiones.IgnoreQueryFilters().Select(p => p.Cui).ToListAsync(ct);
                var f12b = await invierteClient.FetchFormato12BAsync(cuis, ct);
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
                await db.SaveChangesAsync(ct);
                lote.RegistrosAplicados = appliedF12B;
            }

            lote.EstadoLoteId = estExitoso.EstadoLoteId;
            lote.FinalizadoEn = timeProvider.GetUtcNow();
            lote.Detalle = $"Lote completado: {lote.RegistrosAplicados}/{lote.RegistrosLeidos} registros aplicados.";
        }
        catch (Exception ex)
        {
            lote.EstadoLoteId = estFallido.EstadoLoteId;
            lote.FinalizadoEn = timeProvider.GetUtcNow();
            lote.RegistrosError++;
            lote.Detalle = ex.Message;
            db.ErroresCarga.Add(new ErrorCarga
            {
                LoteCargaId = lote.LoteCargaId,
                CodigoError = "SYNC_ERROR",
                Mensaje = ex.Message
            });
        }

        await db.SaveChangesAsync(ct);
        return new LoteCargaDto(
            lote.LoteCargaId, cod, lote.TipoEjecucion, lote.FechaCorte, lote.IniciadoEn, lote.FinalizadoEn,
            lote.EstadoLoteId == estExitoso.EstadoLoteId ? "EXITOSO" : "FALLIDO",
            lote.RegistrosLeidos, lote.RegistrosAplicados, lote.RegistrosError, lote.Detalle);
    }

}
