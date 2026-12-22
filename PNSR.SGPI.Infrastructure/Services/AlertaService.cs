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

public sealed class AlertaService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    AlertEvaluationService alertEvaluationService,
    TimeProvider timeProvider) : IAlertaService
{
    public async Task<AlertasResumenResponse> GetAlertasAsync(string? severidad, CancellationToken ct = default)
    {
        var query = db.Alertas.AsNoTracking()
            .Include(a => a.TipoAlerta)
            .Include(a => a.ProyectoGestion!).ThenInclude(pg => pg.UnidadOrganica)
            .Where(a => a.Vigente);

        if (!currentUser.HasGlobalScope)
        {
            if (currentUser.AllowedUnitIds.Count == 0)
                return new AlertasResumenResponse(0, 0, 0, 0, []);

            query = query.Where(a => a.ProyectoGestion != null && currentUser.AllowedUnitIds.Contains(a.ProyectoGestion.UnidadOrganicaId));
        }

        var all = await query.ToListAsync(ct);

        var mapped = all.Select(a => new AlertaDto(
            a.AlertaId,
            a.TipoAlerta?.Codigo ?? string.Empty,
            a.TipoAlerta?.Titulo ?? string.Empty,
            a.Severidad,
            a.ProyectoGestion?.Cui ?? string.Empty,
            a.ProyectoGestion?.NombreCorto ?? a.ProyectoGestion?.Cui ?? string.Empty,
            a.ProyectoGestion?.UnidadOrganica?.Codigo ?? string.Empty,
            a.Texto, a.Situacion, a.FechaReferencia,
            a.RiesgoId, a.PlanAccionId, a.HitoId, a.ContrasteFuenteId))
            .OrderBy(a => a.Severidad switch { "Crítica" => 0, "Alta" => 1, _ => 2 })
            .ThenBy(a => a.Codigo)
            .ToList();

        var filtered = string.IsNullOrWhiteSpace(severidad)
            ? mapped
            : mapped.Where(a => a.Severidad.Equals(severidad, StringComparison.OrdinalIgnoreCase)).ToList();

        return new AlertasResumenResponse(
            filtered.Count,
            mapped.Count(a => a.Severidad == "Crítica"),
            mapped.Count(a => a.Severidad == "Alta"),
            mapped.Count(a => a.Severidad == "Media"),
            filtered);
    }

    public async Task<int> RecalcularAlertasAsync(CancellationToken ct = default)
    {
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var anioFiscal = await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", 2026, ct);
        var umbralLlega = await parameterCache.GetDecimalAsync("proyeccion.umbral_llega_fisico_pct", 99.5m, ct);
        var diasA02 = await parameterCache.GetIntAsync("alerta.a02.dias_severidad_alta", 5, ct);
        var diasA08 = await parameterCache.GetIntAsync("alerta.a08.dias_sin_revision", 7, ct);
        var diasA16 = await parameterCache.GetIntAsync("alerta.a16.dias_sin_respuesta_upp", 3, ct);
        var diasA17 = await parameterCache.GetIntAsync("alerta.a17.dias_por_validar", 3, ct);
        var fallbackAnt = await parameterCache.GetIntAsync("alerta.anticipacion_fallback_dias", 15, ct);
        var atrPct = await parameterCache.GetDecimalAsync("seguimiento.atraso_umbral_pct", 80m, ct);
        var dfPct = await parameterCache.GetDecimalAsync("seguimiento.desfase_fis_fin_pct", 15m, ct);

        var umbral = await db.UmbralesRiesgo.AsNoTracking()
            .Where(u => u.Activo && u.FechaFinVigencia == null).OrderByDescending(u => u.FechaInicioVigencia).FirstAsync(ct);

        var ants = await db.AnticipacionesAlerta.AsNoTracking().Where(a => a.Activo).ToListAsync(ct);
        var antUo = ants.Where(a => a.UnidadOrganicaId.HasValue)
            .ToDictionary(a => a.UnidadOrganicaId!.Value, a => ((int)a.DiasHito, (int)a.DiasAccion));
        var antPry = ants.Where(a => a.ProyectoGestionId.HasValue)
            .ToDictionary(a => a.ProyectoGestionId!.Value, a => ((int)a.DiasHito, (int)a.DiasAccion));

        var reglasHabilitadas = await db.ReglasAlerta.AsNoTracking()
            .Include(r => r.TipoAlerta)
            .Where(r => r.Activo && r.Habilitada && r.TipoAlerta != null)
            .Select(r => r.TipoAlerta!.Codigo)
            .ToHashSetAsync(ct);

        var proyectos = await db.ProyectoGestiones.IgnoreQueryFilters().AsNoTracking()
            .Include(p => p.CacheSsp!).ThenInclude(c => c.EstadoProyecto)
            .Include(p => p.Hitos)
            .Include(p => p.Riesgos).ThenInclude(r => r.EscalaProbabilidad)
            .Include(p => p.Riesgos).ThenInclude(r => r.EscalaImpacto)
            .Include(p => p.Riesgos).ThenInclude(r => r.EstadoRiesgo)
            .Include(p => p.Riesgos).ThenInclude(r => r.PlanAcciones)
            .Include(p => p.Contrastes).ThenInclude(c => c.EstadoConciliacion)
            .Include(p => p.Contrastes).ThenInclude(c => c.FuenteSecundaria)
            .Where(p => !p.Eliminado && p.Activo)
            .ToListAsync(ct);

        var revisiones = await db.RevisionesRiesgo.AsNoTracking()
            .GroupBy(r => r.ProyectoGestionId)
            .ToDictionaryAsync(g => g.Key, g => g.Max(x => x.FechaRevision), ct);

        var presMap = await db.CacheMefPresupuestos.AsNoTracking()
            .Where(m => m.Mes == 0)
            .GroupBy(m => m.Cui)
            .ToDictionaryAsync(g => g.Key, g => g.OrderByDescending(x => x.Anio).First(), ct);

        var cartasMap = (await db.CartasFianza.AsNoTracking()
            .Where(c => c.Activo && c.FechaVencimiento != default)
            .Select(c => new { c.ProyectoGestionId, c.FechaVencimiento })
            .ToListAsync(ct))
            .GroupBy(c => c.ProyectoGestionId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<DateOnly>)g.Select(x => x.FechaVencimiento).ToList());

        var paralizadasSet = (await db.DestrabeFichas.AsNoTracking()
            .Where(d => d.EstadoObra == "Paralizada" || d.EstadoObra == "PARALIZADA")
            .Select(d => d.ProyectoGestionId)
            .ToListAsync(ct))
            .ToHashSet();

        var inputs = proyectos.Select(p =>
        {
            presMap.TryGetValue(p.Cui, out var pres);
            revisiones.TryGetValue(p.ProyectoGestionId, out var revDate);
            cartasMap.TryGetValue(p.ProyectoGestionId, out var cfDates);
            var estadoObra = p.CacheSsp?.EstadoProyecto?.Codigo;
            var esParalizada = paralizadasSet.Contains(p.ProyectoGestionId)
                || (!string.IsNullOrWhiteSpace(estadoObra) && estadoObra.Contains("Paraliz", StringComparison.OrdinalIgnoreCase));

            return new AlertProjectInput(
                p.ProyectoGestionId, p.Cui, p.UnidadOrganicaId,
                p.CulminaAnioVigente, p.EsMultianualSiguiente,
                pres?.Pim ?? 0m, pres?.Devengado ?? 0m,
                pres is not null ? pres.Devengado / Math.Max(1, fechaCorte.Month) : 0m,
                p.CacheSsp?.AvanceFisicoReal, p.CacheSsp?.RitmoSemanal,
                revDate == default ? null : revDate,
                p.Hitos.Where(h => !h.Eliminado).Select(h => new AlertHitoInput(h.HitoId, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito)).ToList(),
                p.Riesgos.Where(r => !r.Eliminado && r.EscalaProbabilidad != null && r.EscalaImpacto != null && r.EstadoRiesgo != null)
                    .Select(r => new AlertRiesgoInput(
                        r.RiesgoId, r.Codigo, r.HitoId, r.Evento,
                        r.EscalaProbabilidad!.ValorNumerico, r.EscalaImpacto!.ValorNumerico,
                        r.Mitigable, r.EstadoRiesgo!.Codigo, r.EstadoValidacion,
                        r.FechaLimite, r.FechaRegistro, r.FechaActualizacion,
                        r.PlanAcciones.Where(a => !a.Eliminado).Select(a => new AlertAccionInput(a.PlanAccionId, a.Descripcion, a.FechaCompromiso, a.EstadoAccion)).ToList())).ToList(),
                p.Contrastes.Where(c => !c.Eliminado)
                    .Select(c => new AlertContrasteInput(
                        c.ContrasteFuenteId, c.ValorPrimario, c.ValorSecundario, c.DiferenciaAbs,
                        c.UmbralAplicado, c.SuperaUmbral,
                        c.EstadoConciliacion?.Codigo ?? string.Empty,
                        c.FuenteSecundaria?.Codigo ?? "PNSR_CAPTURA")).ToList(),
                AvanceFisicoProg: p.CacheSsp?.AvanceFisicoProg,
                EstadoObra: estadoObra,
                EsParalizada: esParalizada,
                CartasFianzaVencimientos: cfDates);
        }).ToList();

        var config = new AlertEvaluationConfig(
            fechaCorte, anioFiscal, umbralLlega, diasA02, diasA08, diasA16, diasA17, fallbackAnt,
            umbral, antUo, antPry, reglasHabilitadas, atrPct, dfPct);

        var evaluated = alertEvaluationService.EvaluateAll(inputs, config);
        var tipoMap = await db.TiposAlerta.AsNoTracking().ToDictionaryAsync(t => t.Codigo, t => t.TipoAlertaId, ct);
        var existingAll = await db.Alertas.IgnoreQueryFilters().ToListAsync(ct);
        var existingByKey = existingAll.ToDictionary(a => a.ClaveDeduplicacion, StringComparer.Ordinal);
        var activeKeys = evaluated.Select(e => e.ClaveDeduplicacion).ToHashSet(StringComparer.Ordinal);

        var now = timeProvider.GetUtcNow();
        foreach (var ex in existingAll.Where(a => a.Vigente && !activeKeys.Contains(a.ClaveDeduplicacion)))
        {
            ex.Vigente = false;
            ex.FechaResolucion = now;
        }

        foreach (var ev in evaluated)
        {
            if (!tipoMap.TryGetValue(ev.TipoAlertaCodigo, out var tipoId)) continue;
            if (existingByKey.TryGetValue(ev.ClaveDeduplicacion, out var ex))
            {
                ex.Severidad = ev.Severidad;
                ex.Texto = ev.Texto;
                ex.Situacion = ev.Situacion;
                ex.FechaReferencia = ev.FechaReferencia;
                ex.FechaCorte = ev.FechaCorte;
                ex.Vigente = true;
                ex.FechaResolucion = null;
            }
            else
            {
                db.Alertas.Add(new Alerta
                {
                    TipoAlertaId = tipoId,
                    Severidad = ev.Severidad,
                    ProyectoGestionId = ev.ProyectoGestionId,
                    RiesgoId = ev.RiesgoId,
                    PlanAccionId = ev.PlanAccionId,
                    HitoId = ev.HitoId,
                    ContrasteFuenteId = ev.ContrasteFuenteId,
                    Texto = ev.Texto,
                    Situacion = ev.Situacion,
                    FechaReferencia = ev.FechaReferencia,
                    FechaCorte = ev.FechaCorte,
                    ClaveDeduplicacion = ev.ClaveDeduplicacion,
                    Vigente = true
                });
            }
        }

        await db.SaveChangesAsync(ct);
        return evaluated.Count;
    }

}
