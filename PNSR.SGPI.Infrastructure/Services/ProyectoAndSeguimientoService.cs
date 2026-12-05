using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class ProyectoAndSeguimientoService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    IServiceScopeFactory scopeFactory,
    ProjectProjectionService projectionService,
    RiskScoringService riskScoringService,
    ProgressReconciliationService reconciliationService,
    TimeProvider timeProvider) : IProyectoService, ISeguimientoService
{
    public async Task<DashboardResumenDto> GetDashboardResumenAsync(
        string? uo, string? pri, string? tipoCartera, CancellationToken ct = default)
    {
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var diasAlDia = await parameterCache.GetIntAsync("seguimiento.dias_al_dia", 7, ct);

        var proyectos = await QueryScopedProjectsAsync(ct);

        if (!string.IsNullOrWhiteSpace(uo))
            proyectos = proyectos.Where(p => p.UnidadOrganicaCodigo.Equals(uo, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(tipoCartera))
            proyectos = proyectos.Where(p => p.TipoCartera.Equals(tipoCartera, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(pri) && pri != "todos")
            proyectos = proyectos.Where(p => string.Equals(p.TipoPriorizacion, pri, StringComparison.OrdinalIgnoreCase)).ToList();

        var ids = proyectos.Select(p => p.ProyectoGestionId).ToHashSet();
        var filterByIds = ids.Count <= 200;

        var riesgosActivos = (await (filterByIds
                ? db.Riesgos.AsNoTracking().Where(r => ids.Contains(r.ProyectoGestionId))
                : db.Riesgos.AsNoTracking())
            .Include(r => r.EscalaProbabilidad)
            .Include(r => r.EscalaImpacto)
            .Include(r => r.NivelRiesgo)
            .Include(r => r.EstadoRiesgo)
            .ToListAsync(ct))
            .Where(r => ids.Contains(r.ProyectoGestionId) && r.EstadoRiesgo is not null && riskScoringService.IsActiveRisk(r.EstadoRiesgo.Codigo))
            .ToList();

        var alertasCriticas = filterByIds
            ? await db.Alertas.AsNoTracking().CountAsync(a => a.Vigente && a.Severidad == "Crítica" && ids.Contains(a.ProyectoGestionId), ct)
            : (await db.Alertas.AsNoTracking()
                .Where(a => a.Vigente && a.Severidad == "Crítica")
                .Select(a => a.ProyectoGestionId)
                .ToListAsync(ct))
                .Count(id => ids.Contains(id));

        var ultimosSegs = (await (filterByIds
                ? db.SeguimientosSemanales.AsNoTracking().Where(s => ids.Contains(s.ProyectoGestionId))
                : db.SeguimientosSemanales.AsNoTracking())
            .GroupBy(s => s.ProyectoGestionId)
            .Select(g => new { ProyectoId = g.Key, Ultima = g.Max(x => x.FechaCorte) })
            .ToListAsync(ct))
            .Where(x => ids.Contains(x.ProyectoId))
            .ToDictionary(x => x.ProyectoId, x => x.Ultima);

        var alDiaCount = proyectos.Count(p =>
            ultimosSegs.TryGetValue(p.ProyectoGestionId, out var ult)
            && projectionService.IsSeguimientoAlDia(ult, fechaCorte, diasAlDia));

        var pimTotal = proyectos.Sum(p => p.Pim ?? 0m);
        var devTotal = proyectos.Sum(p => p.Devengado ?? 0m);
        var ejecPct = pimTotal > 0m ? Math.Round((devTotal / pimTotal) * 100m, 2) : 0m;

        var porUnidad = proyectos
            .GroupBy(p => new { p.UnidadOrganicaCodigo, p.UnidadOrganicaSigla })
            .Select(g =>
            {
                var pim = g.Sum(x => x.Pim ?? 0m);
                var dev = g.Sum(x => x.Devengado ?? 0m);
                return new DashboardUoResumenDto(
                    g.Key.UnidadOrganicaCodigo,
                    g.Key.UnidadOrganicaSigla,
                    g.Count(),
                    pim,
                    dev,
                    pim > 0m ? Math.Round((dev / pim) * 100m, 2) : 0m);
            })
            .OrderBy(u => u.UnidadCodigo)
            .ToList();

        var matriz = riesgosActivos
            .Where(r => r.EscalaProbabilidad is not null && r.EscalaImpacto is not null)
            .GroupBy(r => new { P = r.EscalaProbabilidad!.Etiqueta, I = r.EscalaImpacto!.Etiqueta })
            .Select(g => new DashboardMatrizCeldaDto(g.Key.P, g.Key.I, g.Count()))
            .ToList();

        return new DashboardResumenDto(
            fechaCorte,
            proyectos.Count,
            pimTotal,
            devTotal,
            ejecPct,
            proyectos.Count(p => !string.IsNullOrEmpty(p.TipoPriorizacion)),
            riesgosActivos.Count(r => r.NivelRiesgo?.Codigo == "CRITICO"),
            riesgosActivos.Count(r => r.NivelRiesgo?.Codigo == "ALTA"),
            alertasCriticas,
            alDiaCount,
            porUnidad,
            matriz);
    }

    public async Task<BusquedaGlobalResponse> SearchGlobalAsync(string query, CancellationToken ct = default)
    {
        var q = (query ?? string.Empty).Trim();
        if (q.Length < 2)
            return new BusquedaGlobalResponse(q, []);

        var results = new List<BusquedaGlobalItemDto>();
        var qLower = q.ToLowerInvariant();

        var proyectos = await QueryScopedProjectsAsync(ct);
        var scopedIds = proyectos.Select(p => p.ProyectoGestionId).ToHashSet();

        foreach (var p in proyectos
            .Where(p => p.Cui.Contains(q, StringComparison.OrdinalIgnoreCase)
                || p.NombreCorto.ToLowerInvariant().Contains(qLower)
                || p.NombreOficial.ToLowerInvariant().Contains(qLower))
            .Take(6))
        {
            results.Add(new BusquedaGlobalItemDto("proj", p.Cui, p.Cui, p.NombreOficial, $"{p.UnidadOrganicaSigla} · {p.EtapaProyectoDescripcion}"));
        }

        var riesgos = scopedIds.Count == 0
            ? []
            : await db.Riesgos.AsNoTracking()
                .Include(r => r.ProyectoGestion)
                .Where(r => scopedIds.Contains(r.ProyectoGestionId) && (r.Codigo.Contains(q) || r.Evento.Contains(q)))
                .Take(4)
                .ToListAsync(ct);

        foreach (var r in riesgos)
        {
            results.Add(new BusquedaGlobalItemDto("risk", r.RiesgoId.ToString(), r.ProyectoGestion?.Cui ?? string.Empty, r.Codigo, r.Evento));
        }

        var compromisos = scopedIds.Count == 0
            ? []
            : await db.Compromisos.AsNoTracking()
                .Include(c => c.ProyectoGestion)
                .Where(c => scopedIds.Contains(c.ProyectoGestionId) && (c.Codigo.Contains(q) || c.Problema.Contains(q) || c.Decision.Contains(q)))
                .Take(4)
                .ToListAsync(ct);

        foreach (var c in compromisos)
        {
            results.Add(new BusquedaGlobalItemDto("comp", c.CompromisoId.ToString(), c.ProyectoGestion?.Cui ?? string.Empty, c.Codigo, c.Decision));
        }

        return new BusquedaGlobalResponse(q, results.Take(12).ToList());
    }

    public async Task<PagedResult<ProyectoResumenDto>> GetProyectosAsync(ProyectoFilterQuery filter, CancellationToken ct = default)
    {
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var proyectos = await QueryScopedProjectsAsync(ct);

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var ql = filter.Q.Trim().ToLowerInvariant();
            proyectos = proyectos.Where(p =>
                p.Cui.Contains(ql, StringComparison.OrdinalIgnoreCase)
                || p.NombreCorto.ToLowerInvariant().Contains(ql)
                || p.NombreOficial.ToLowerInvariant().Contains(ql)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(filter.Uo))
            proyectos = proyectos.Where(p => p.UnidadOrganicaCodigo.Equals(filter.Uo, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.TipoCartera))
            proyectos = proyectos.Where(p => p.TipoCartera.Equals(filter.TipoCartera, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Dep))
            proyectos = proyectos.Where(p => string.Equals(p.Departamento, filter.Dep, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Prov))
            proyectos = proyectos.Where(p => string.Equals(p.Provincia, filter.Prov, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Dist))
            proyectos = proyectos.Where(p => string.Equals(p.Distrito, filter.Dist, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Etapa))
            proyectos = proyectos.Where(p => p.EtapaProyectoCodigo.Equals(filter.Etapa, StringComparison.OrdinalIgnoreCase) || p.EtapaProyectoDescripcion.Equals(filter.Etapa, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Est))
            proyectos = proyectos.Where(p => p.EstadoProyectoCodigo.Equals(filter.Est, StringComparison.OrdinalIgnoreCase) || p.EstadoProyectoDescripcion.Equals(filter.Est, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Culm))
            proyectos = proyectos.Where(p => p.CulminaAnioVigente.Equals(filter.Culm, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Pri))
            proyectos = proyectos.Where(p => string.Equals(p.TipoPriorizacion, filter.Pri, StringComparison.OrdinalIgnoreCase)).ToList();
        if (filter.Mine && currentUser.UsuarioId.HasValue)
        {
            proyectos = proyectos.Where(p => p.UsuarioIdResponsable == currentUser.UsuarioId.Value).ToList();
        }

        var ids = proyectos.Select(p => p.ProyectoGestionId).ToHashSet();
        var cuiSet = proyectos.Select(p => p.Cui).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var filterByIds = ids.Count <= 200;

        var versions = await (filterByIds
                ? db.ProyectoGestiones.AsNoTracking().Where(pg => ids.Contains(pg.ProyectoGestionId))
                : db.ProyectoGestiones.AsNoTracking())
            .Select(pg => new { pg.ProyectoGestionId, pg.VersionRegistro })
            .ToDictionaryAsync(pg => pg.ProyectoGestionId, pg => pg.VersionRegistro, ct);

        var contratosByCui = (await (filterByIds
                ? db.CacheSspProyectos.AsNoTracking().Where(c => cuiSet.Contains(c.Cui))
                : db.CacheSspProyectos.AsNoTracking())
            .Select(c => new { c.Cui, c.ContratoJson })
            .ToListAsync(ct))
            .Where(c => cuiSet.Contains(c.Cui))
            .GroupBy(c => c.Cui, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().ContratoJson, StringComparer.OrdinalIgnoreCase);

        var hitosByPry = (await (filterByIds
                ? db.Hitos.AsNoTracking().Where(h => ids.Contains(h.ProyectoGestionId))
                : db.Hitos.AsNoTracking())
            .Select(h => new { h.ProyectoGestionId, h.HitoId, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, h.VersionRegistro })
            .OrderBy(h => h.FechaProgramada)
            .ToListAsync(ct))
            .Where(h => ids.Contains(h.ProyectoGestionId))
            .GroupBy(h => h.ProyectoGestionId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<HitoDto>)g.Select(h => new HitoDto(h.HitoId, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, h.VersionRegistro)).ToList());

        var curvasByCui = (await (filterByIds
                ? db.CacheCurvaSOficiales.AsNoTracking().Where(c => cuiSet.Contains(c.Cui))
                : db.CacheCurvaSOficiales.AsNoTracking())
            .Select(c => new { c.Cui, c.FechaPunto, c.ProgramadoPct, c.FisicoPct, c.FinancieroPct })
            .OrderBy(c => c.FechaPunto)
            .ToListAsync(ct))
            .Where(c => cuiSet.Contains(c.Cui))
            .GroupBy(c => c.Cui, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CurvaSPuntoDto>)g.Select(c => new CurvaSPuntoDto(c.FechaPunto, c.ProgramadoPct, c.FisicoPct, c.FinancieroPct)).ToList(),
                StringComparer.OrdinalIgnoreCase);

        var umbral = await db.UmbralesRiesgo.AsNoTracking()
            .Where(u => u.Activo && u.FechaFinVigencia == null)
            .OrderByDescending(u => u.FechaInicioVigencia)
            .FirstOrDefaultAsync(ct)
            ?? new Domain.Entities.Cfg.UmbralRiesgo { UmbralRiesgoId = 1, CorteBajaMax = 0.050m, CorteAltaMin = 0.180m };

        var riesgos = (await (filterByIds
                ? db.Riesgos.AsNoTracking().Where(r => ids.Contains(r.ProyectoGestionId))
                : db.Riesgos.AsNoTracking())
            .Select(r => new
            {
                r.ProyectoGestionId,
                r.Mitigable,
                ProbVal = r.EscalaProbabilidad != null ? (decimal?)r.EscalaProbabilidad.ValorNumerico : null,
                ImpVal = r.EscalaImpacto != null ? (decimal?)r.EscalaImpacto.ValorNumerico : null,
                EstadoCod = r.EstadoRiesgo != null ? r.EstadoRiesgo.Codigo : null
            })
            .ToListAsync(ct))
            .Where(r => ids.Contains(r.ProyectoGestionId))
            .ToList();

        var alertasCriticasPorPry = (await (filterByIds
                ? db.Alertas.AsNoTracking().Where(a => a.Vigente && a.Severidad == "Crítica" && ids.Contains(a.ProyectoGestionId))
                : db.Alertas.AsNoTracking().Where(a => a.Vigente && a.Severidad == "Crítica"))
            .GroupBy(a => a.ProyectoGestionId)
            .Select(g => new { ProyectoGestionId = g.Key, Count = g.Count() })
            .ToListAsync(ct))
            .Where(x => ids.Contains(x.ProyectoGestionId))
            .ToDictionary(x => x.ProyectoGestionId, x => x.Count);

        var discrepanciasPorPry = (await (filterByIds
                ? db.ContrastesFuente.AsNoTracking()
                    .Where(c => ids.Contains(c.ProyectoGestionId) && c.SuperaUmbral && c.EstadoConciliacion != null && c.EstadoConciliacion.Codigo == "PENDIENTE")
                : db.ContrastesFuente.AsNoTracking()
                    .Where(c => c.SuperaUmbral && c.EstadoConciliacion != null && c.EstadoConciliacion.Codigo == "PENDIENTE"))
            .Select(c => c.ProyectoGestionId)
            .Distinct()
            .ToListAsync(ct))
            .Where(id => ids.Contains(id))
            .ToHashSet();

        var mapped = proyectos.Select(p =>
        {
            var pRisks = riesgos
                .Where(r => r.ProyectoGestionId == p.ProyectoGestionId && r.ProbVal != null && r.ImpVal != null && r.EstadoCod != null)
                .Select(r => (r.ProbVal!.Value, r.ImpVal!.Value, r.Mitigable, r.EstadoCod!));

            var nivel = riskScoringService.EvaluateProjectRiskLevel(pRisks, umbral);

            var pim = p.Pim ?? 0m;
            var dev = p.Devengado ?? 0m;
            var devMes = Math.Round(dev / Math.Max(1, fechaCorte.Month), 2);
            var zonaNorm = NormalizeZonaFront(p.ZonaGeografica);
            var etapaFront = NormalizeEtapaFront(p.EtapaProyectoCodigo, p.EtapaProyectoDescripcion);
            var modFront = NormalizeModalidadFront(p.ModalidadEjecucionCodigo, p.ModalidadEjecucionDescripcion);
            var estFront = NormalizeEstadoFront(p.EstadoProyectoCodigo, p.EstadoProyectoDescripcion);

            var curvaList = curvasByCui.GetValueOrDefault(p.Cui) ?? [];
            var hitosList = hitosByPry.GetValueOrDefault(p.ProyectoGestionId) ?? [];

            return new ProyectoResumenDto(
                p.Cui,
                string.IsNullOrWhiteSpace(p.NombreCorto) ? p.NombreOficial : p.NombreCorto,
                p.NombreOficial,
                p.UnidadOrganicaCodigo,
                p.TipoCartera,
                etapaFront, modFront, estFront,
                FormatDepartmentTitle(p.Departamento), FormatDepartmentTitle(p.Provincia), FormatDepartmentTitle(p.Distrito),
                pim, dev, p.AvanceFisicoReal, p.AvanceFisicoProg,
                p.CulminaAnioVigente, p.TipoPriorizacion ?? string.Empty,
                nivel,
                alertasCriticasPorPry.GetValueOrDefault(p.ProyectoGestionId, 0),
                discrepanciasPorPry.Contains(p.ProyectoGestionId),
                versions.GetValueOrDefault(p.ProyectoGestionId, 1),
                Lat: (double?)p.Latitud,
                Lng: (double?)p.Longitud,
                Zona: zonaNorm,
                Benef: p.Beneficiarios ?? 0,
                Conex: p.Conexiones ?? 0,
                CostoInversion: p.CostoInversion,
                DeficitEstimado: p.DeficitEstimado,
                Ritmo: p.RitmoSemanal,
                DevMes: devMes,
                FinObra: p.FechaTerminoVigente,
                Pia: p.Pia ?? 0m,
                Certificado: p.Certificado ?? 0m,
                Comprometido: p.Comprometido ?? 0m,
                ContratoJson: contratosByCui.GetValueOrDefault(p.Cui),
                Asig: p.UsuarioIdResponsable?.ToString(),
                Hitos: hitosList,
                CurvaS: curvaList);
        }).ToList();

        if (!string.IsNullOrWhiteSpace(filter.Niv))
            mapped = mapped.Where(x => string.Equals(x.RiesgoNivel, filter.Niv, StringComparison.OrdinalIgnoreCase)).ToList();

        var facets = mapped.GroupBy(x => x.Etapa).ToDictionary(g => g.Key, g => g.Count());

        mapped = filter.Sort.ToLowerInvariant() switch
        {
            "nombre" => mapped.OrderBy(x => x.Corto).ToList(),
            "cui" => mapped.OrderBy(x => x.Cui).ToList(),
            "avance" => mapped.OrderByDescending(x => x.Fis ?? -1m).ToList(),
            "ejec" => mapped.OrderByDescending(x => x.Pim > 0 ? x.Dev / x.Pim : 0m).ToList(),
            "desv" => mapped.OrderByDescending(x => (x.Prog ?? 0m) - (x.Fis ?? 0m)).ToList(),
            _ => mapped.OrderBy(x => x.RiesgoNivel switch { "CRÍTICO" => 0, "ALTA" => 1, "MODERADA" => 2, "BAJA" => 3, _ => 4 }).ThenBy(x => x.Cui).ToList()
        };

        var total = mapped.Count;
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 5000);
        var slice = mapped.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PagedResult<ProyectoResumenDto>(slice, page, pageSize, total, facets);
    }

    public async Task<ProyectoFicha360Dto> GetFicha360Async(string cui, CancellationToken ct = default)
    {
        await EnsureInitialSspPortfolioSyncedAsync(ct);

        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var anioFiscal = await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", fechaCorte.Year, ct);
        var umbralLlega = await parameterCache.GetDecimalAsync("proyeccion.umbral_llega_fisico_pct", 99.5m, ct);
        var alertaEjec = await parameterCache.GetDecimalAsync("proyeccion.alerta_ejecucion_pct", 80.0m, ct);

        var pg = await db.ProyectoGestiones.AsNoTracking()
            .Include(p => p.CacheSsp!).ThenInclude(c => c.EtapaProyecto)
            .Include(p => p.CacheSsp!).ThenInclude(c => c.ModalidadEjecucion)
            .Include(p => p.CacheSsp!).ThenInclude(c => c.EstadoProyecto)
            .Include(p => p.CacheSsp!).ThenInclude(c => c.Ubigeo)
            .Include(p => p.UnidadOrganica)
            .Include(p => p.Priorizacion)
            .FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);

        EnsureProjectAccess(pg);

        var presRow = await db.CacheMefPresupuestos.AsNoTracking()
            .Where(m => m.Cui == cui && m.Mes == 0)
            .OrderByDescending(m => m.Anio).ThenByDescending(m => m.FechaCorte)
            .FirstOrDefaultAsync(ct);

        var presDto = presRow is null ? null : new PresupuestoDto(
            presRow.Anio, presRow.Pia, presRow.Pim, presRow.Certificado, presRow.Comprometido,
            presRow.Devengado, presRow.Girado, presRow.EstadoSsi);

        var devMensual = await db.ProyeccionesFinancieras.AsNoTracking()
            .Where(pf => pf.ProyectoGestionId == pg.ProyectoGestionId && pf.Anio == anioFiscal)
            .Select(pf => (decimal?)pf.DevengadoProyectado)
            .AverageAsync(ct) ?? (presRow is not null ? presRow.Devengado / Math.Max(1, fechaCorte.Month) : 0m);

        var proyeccion = projectionService.ComputeProyeccion(
            presRow?.Pim ?? 0m, presRow?.Devengado ?? 0m, devMensual,
            pg.CacheSsp?.AvanceFisicoReal, pg.CacheSsp?.RitmoSemanal,
            fechaCorte, anioFiscal, umbralLlega);

        var curvaS = await db.CacheCurvaSOficiales.AsNoTracking()
            .Where(c => c.Cui == cui)
            .OrderBy(c => c.FechaPunto)
            .Select(c => new CurvaSPuntoDto(c.FechaPunto, c.ProgramadoPct, c.FisicoPct, c.FinancieroPct))
            .ToListAsync(ct);

        var hitos = await db.Hitos.AsNoTracking()
            .Where(h => h.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderBy(h => h.FechaProgramada)
            .Select(h => new HitoDto(h.HitoId, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, h.VersionRegistro))
            .ToListAsync(ct);

        var riesgosEntities = await db.Riesgos.AsNoTracking()
            .Include(r => r.EscalaProbabilidad)
            .Include(r => r.EscalaImpacto)
            .Include(r => r.NivelRiesgo)
            .Include(r => r.EstadoRiesgo)
            .Include(r => r.Categorias).ThenInclude(rc => rc.CategoriaRiesgo)
            .Include(r => r.PlanAcciones)
            .Where(r => r.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderByDescending(r => r.PuntajeCalculado)
            .ToListAsync(ct);

        var riesgosDtos = riesgosEntities.Select(r => new RiesgoResumenDto(
            r.RiesgoId, r.Codigo, cui, pg.NombreCorto ?? cui, pg.UnidadOrganica?.Codigo ?? string.Empty,
            r.EscalaProbabilidad?.Etiqueta ?? string.Empty, r.EscalaImpacto?.Etiqueta ?? string.Empty,
            r.PuntajeCalculado, r.NivelRiesgo?.Codigo == "CRITICO" ? "CRÍTICO" : (r.NivelRiesgo?.Codigo ?? "BAJA"),
            r.Mitigable, r.EstadoRiesgo?.Descripcion ?? string.Empty, r.EstadoValidacion, r.Evento,
            r.Categorias.Where(c => c.CategoriaRiesgo != null).Select(c => c.CategoriaRiesgo!.Descripcion).ToList(),
            r.PlanAcciones.Count(a => !a.Eliminado), r.VersionRegistro)).ToList();

        var compromisos = await db.Compromisos.AsNoTracking()
            .Include(c => c.Evidencias)
            .Where(c => c.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderBy(c => c.FechaCompromiso)
            .Select(c => new CompromisoDto(
                c.CompromisoId, c.Codigo, cui, pg.NombreCorto ?? cui, pg.UnidadOrganica != null ? pg.UnidadOrganica.Codigo : string.Empty,
                c.Problema, c.Decision, c.ResponsableTexto, c.FechaCompromiso, c.EstadoCompromiso, c.FechaRegistro,
                c.Evidencias.Select(e => e.ArchivoId).ToList(), c.VersionRegistro, c.TipoCompromiso))
            .ToListAsync(ct);

        var contrastes = await db.ContrastesFuente.AsNoTracking()
            .Include(c => c.FuentePrimaria)
            .Include(c => c.FuenteSecundaria)
            .Include(c => c.EstadoConciliacion)
            .Where(c => c.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderByDescending(c => c.FechaCorte)
            .Select(c => new ContrasteFuenteDto(
                c.ContrasteFuenteId, c.MetricaCodigo, c.FechaCorte,
                c.FuentePrimaria != null ? c.FuentePrimaria.Codigo : "SSP", c.ValorPrimario,
                c.FuenteSecundaria != null ? c.FuenteSecundaria.Codigo : string.Empty, c.ValorSecundario,
                c.DiferenciaAbs, c.UmbralAplicado, c.SuperaUmbral,
                c.EstadoConciliacion != null ? c.EstadoConciliacion.Codigo : string.Empty,
                c.ComentarioConciliacion))
            .ToListAsync(ct);

        var hitosVencidos = hitos.Where(h => h.Estado != "Cumplido" && !h.FechaReal.HasValue && h.FechaProgramada < fechaCorte)
            .Select(h => h.Descripcion).ToList();

        var riesgosActivosParaIa = riesgosDtos
            .Where(r => riskScoringService.IsActiveRisk(r.Estado))
            .Select(r => (r.Codigo, r.Evento, r.Nivel, r.AccionesCount))
            .ToList();

        var lecturaIa = projectionService.BuildIaLectura(proyeccion, pg.CacheSsp?.RitmoSemanal, anioFiscal, alertaEjec, hitosVencidos, riesgosActivosParaIa);

        var finPct = curvaS.LastOrDefault()?.Fin;
        var cpi = projectionService.ComputeCpi(pg.CacheSsp?.AvanceFisicoReal, finPct);
        var spi = projectionService.ComputeSpi(pg.CacheSsp?.AvanceFisicoReal, pg.CacheSsp?.AvanceFisicoProg);

        var alertasCriticas = await db.Alertas.AsNoTracking()
            .CountAsync(a => a.Vigente && a.Severidad == "Crítica" && a.ProyectoGestionId == pg.ProyectoGestionId, ct);

        var etapaFront = NormalizeEtapaFront(pg.CacheSsp?.EtapaProyecto?.Codigo, pg.CacheSsp?.EtapaProyecto?.Descripcion);
        var modFront = NormalizeModalidadFront(pg.CacheSsp?.ModalidadEjecucion?.Codigo, pg.CacheSsp?.ModalidadEjecucion?.Descripcion);
        var estFront = NormalizeEstadoFront(pg.CacheSsp?.EstadoProyecto?.Codigo, pg.CacheSsp?.EstadoProyecto?.Descripcion);

        var resumen = new ProyectoResumenDto(
            cui, pg.NombreCorto ?? pg.CacheSsp?.NombreOficial ?? cui, pg.CacheSsp?.NombreOficial ?? string.Empty,
            pg.UnidadOrganica?.Codigo ?? string.Empty, pg.TipoCartera,
            etapaFront, modFront, estFront,
            FormatDepartmentTitle(pg.CacheSsp?.Ubigeo?.Departamento),
            FormatDepartmentTitle(pg.CacheSsp?.Ubigeo?.Provincia),
            FormatDepartmentTitle(pg.CacheSsp?.Ubigeo?.Distrito),
            presRow?.Pim ?? 0m, presRow?.Devengado ?? 0m,
            pg.CacheSsp?.AvanceFisicoReal, pg.CacheSsp?.AvanceFisicoProg,
            pg.CulminaAnioVigente, pg.Priorizacion?.TipoPriorizacion ?? string.Empty,
            riesgosDtos.FirstOrDefault(r => riskScoringService.IsActiveRisk(r.Estado))?.Nivel,
            alertasCriticas,
            contrastes.Any(c => c.SuperaUmbral && c.EstadoConciliacion == "PENDIENTE"),
            pg.VersionRegistro,
            Lat: (double?)pg.CacheSsp?.Latitud,
            Lng: (double?)pg.CacheSsp?.Longitud,
            Zona: NormalizeZonaFront(pg.CacheSsp?.Ubigeo?.ZonaGeografica),
            Benef: pg.CacheSsp?.Beneficiarios ?? 0,
            Conex: pg.CacheSsp?.Conexiones ?? 0,
            CostoInversion: pg.CacheSsp?.CostoInversion ?? 0m,
            DeficitEstimado: pg.CacheSsp?.DeficitEstimado ?? 0m,
            Ritmo: pg.CacheSsp?.RitmoSemanal,
            DevMes: Math.Round((presRow?.Devengado ?? 0m) / Math.Max(1, fechaCorte.Month), 2),
            FinObra: pg.CacheSsp?.FechaTerminoVigente,
            Pia: presRow?.Pia ?? 0m,
            Certificado: presRow?.Certificado ?? 0m,
            Comprometido: presRow?.Comprometido ?? 0m,
            ContratoJson: pg.CacheSsp?.ContratoJson,
            Asig: pg.UsuarioIdResponsable?.ToString(),
            Hitos: hitos,
            CurvaS: curvaS);

        return new ProyectoFicha360Dto(
            resumen, presDto, proyeccion, lecturaIa, cpi, spi,
            pg.CacheSsp?.ContratoJson, pg.CacheSsp?.Beneficiarios, pg.CacheSsp?.Conexiones,
            pg.CacheSsp?.CostoInversion ?? 0m, pg.CacheSsp?.DeficitEstimado ?? 0m,
            pg.CacheSsp?.FechaTerminoVigente, curvaS, hitos, riesgosDtos, compromisos, contrastes);
    }

    public async Task<HitoDto> ReprogramarHitoAsync(
        string cui, long hitoId, ReprogramarHitoRequest request, int? ifMatchVersion, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        var hito = await db.Hitos.FirstOrDefaultAsync(h => h.HitoId == hitoId && h.ProyectoGestionId == pg.ProyectoGestionId, ct)
            ?? throw new NotFoundException("Hito", hitoId);

        if (ifMatchVersion.HasValue && hito.VersionRegistro != ifMatchVersion.Value)
            throw new ConcurrencyConflictException("Hito", hitoId.ToString(), ifMatchVersion.Value, hito.VersionRegistro);

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            db.HitoReprogramaciones.Add(new HitoReprogramacion
            {
                HitoId = hito.HitoId,
                FechaAnterior = hito.FechaProgramada,
                FechaNueva = request.FechaNueva,
                Motivo = request.Motivo.Trim(),
                DocumentoSustento = request.DocumentoSustento,
                UsuarioId = userId
            });

            hito.FechaProgramada = request.FechaNueva;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return new HitoDto(hito.HitoId, hito.CodigoHito, hito.TipoHito, hito.Descripcion, hito.FechaProgramada, hito.FechaReal, hito.EstadoHito, hito.VersionRegistro);
    }

    public async Task<ContrasteFuenteDto> ConciliarContrasteAsync(
        string cui, long contrasteId, ConciliarContrasteRequest request, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        var contraste = await db.ContrastesFuente
            .Include(c => c.FuentePrimaria)
            .Include(c => c.FuenteSecundaria)
            .Include(c => c.EstadoConciliacion)
            .FirstOrDefaultAsync(c => c.ContrasteFuenteId == contrasteId && c.ProyectoGestionId == pg.ProyectoGestionId, ct)
            ?? throw new NotFoundException("ContrasteFuente", contrasteId);

        var decisionCod = reconciliationService.ValidateConciliationDecision(
            contraste.EstadoConciliacion?.Codigo ?? string.Empty, request.Decision, request.Comentario);

        var nuevoEstado = await db.EstadosConciliacion.FirstAsync(e => e.Codigo == decisionCod, ct);

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            contraste.EstadoConciliacionId = nuevoEstado.EstadoConciliacionId;
            contraste.ComentarioConciliacion = request.Comentario.Trim();
            contraste.UsuarioIdConciliador = currentUser.UsuarioId;
            contraste.FechaConciliacion = timeProvider.GetUtcNow();

            // Resolver alerta A18 asociada
            var alertasA18 = await db.Alertas
                .Where(a => a.ContrasteFuenteId == contraste.ContrasteFuenteId && a.Vigente)
                .ToListAsync(ct);
            foreach (var al in alertasA18)
            {
                al.Vigente = false;
                al.FechaResolucion = timeProvider.GetUtcNow();
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return new ContrasteFuenteDto(
            contraste.ContrasteFuenteId, contraste.MetricaCodigo, contraste.FechaCorte,
            contraste.FuentePrimaria?.Codigo ?? "SSP", contraste.ValorPrimario,
            contraste.FuenteSecundaria?.Codigo ?? string.Empty, contraste.ValorSecundario,
            contraste.DiferenciaAbs, contraste.UmbralAplicado, contraste.SuperaUmbral,
            nuevoEstado.Codigo, contraste.ComentarioConciliacion);
    }

    public async Task<SeguimientoBandejaResponse> GetBandejaAsync(CancellationToken ct = default)
    {
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var diasAlDia = await parameterCache.GetIntAsync("seguimiento.dias_al_dia", 7, ct);
        var proyectos = await QueryScopedProjectsAsync(ct);
        var ids = proyectos.Select(p => p.ProyectoGestionId).ToHashSet();
        var filterByIds = ids.Count <= 200;

        var segs = (await (filterByIds
                ? db.SeguimientosSemanales.AsNoTracking().Where(s => ids.Contains(s.ProyectoGestionId))
                : db.SeguimientosSemanales.AsNoTracking())
            .OrderByDescending(s => s.FechaCorte)
            .ToListAsync(ct))
            .Where(s => ids.Contains(s.ProyectoGestionId));

        var latestByProj = segs.GroupBy(s => s.ProyectoGestionId).ToDictionary(g => g.Key, g => g.First());

        var discrepancias = (await (filterByIds
                ? db.ContrastesFuente.AsNoTracking()
                    .Where(c => ids.Contains(c.ProyectoGestionId) && c.SuperaUmbral && c.EstadoConciliacion != null && c.EstadoConciliacion.Codigo == "PENDIENTE")
                : db.ContrastesFuente.AsNoTracking()
                    .Where(c => c.SuperaUmbral && c.EstadoConciliacion != null && c.EstadoConciliacion.Codigo == "PENDIENTE"))
            .Select(c => c.ProyectoGestionId)
            .Distinct()
            .ToListAsync(ct))
            .Where(id => ids.Contains(id))
            .ToHashSet();

        var items = proyectos.Select(p =>
        {
            latestByProj.TryGetValue(p.ProyectoGestionId, out var seg);
            var alDia = projectionService.IsSeguimientoAlDia(seg?.FechaCorte, fechaCorte, diasAlDia);
            return new SeguimientoBandejaItemDto(
                p.Cui, p.NombreCorto, p.UnidadOrganicaCodigo, p.EtapaProyectoDescripcion,
                p.AvanceFisicoReal, seg?.AvanceFisico, seg?.FechaCorte, alDia,
                seg?.DetalleSituacional, seg?.RevisoRiesgos ?? false,
                discrepancias.Contains(p.ProyectoGestionId));
        })
        .OrderBy(x => x.AlDia)
        .ThenBy(x => x.Cui)
        .ToList();

        var alDiaCount = items.Count(x => x.AlDia);
        var pct = items.Count > 0 ? Math.Round((decimal)alDiaCount / items.Count * 100m, 1) : 0m;

        return new SeguimientoBandejaResponse(fechaCorte, items.Count, alDiaCount, pct, items);
    }

    public async Task<SeguimientoBandejaItemDto> RegistrarSeguimientoAsync(
        string cui, SeguimientoSemanalRequest request, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        var pg = await db.ProyectoGestiones
            .Include(p => p.CacheSsp!).ThenInclude(c => c.EtapaProyecto)
            .Include(p => p.UnidadOrganica)
            .FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        if (request.ArchivoEvidenciaId.HasValue)
        {
            var existeArchivo = await db.Archivos.AnyAsync(a => a.ArchivoId == request.ArchivoEvidenciaId.Value, ct);
            if (!existeArchivo)
                throw new NotFoundException("Archivo", request.ArchivoEvidenciaId.Value);
        }

        SeguimientoSemanal? seg = null;
        var tieneDiscrepancia = false;

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            seg = await db.SeguimientosSemanales
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.ProyectoGestionId == pg.ProyectoGestionId && s.FechaCorte == fechaCorte, ct);

            if (seg is null)
            {
                seg = new SeguimientoSemanal
                {
                    ProyectoGestionId = pg.ProyectoGestionId,
                    FechaCorte = fechaCorte,
                    AvanceFisico = request.Fis,
                    DetalleSituacional = request.Det.Trim(),
                    RevisoRiesgos = request.ReviewedRisks,
                    ArchivoId = request.ArchivoEvidenciaId,
                    UsuarioId = userId
                };
                db.SeguimientosSemanales.Add(seg);
                await db.SaveChangesAsync(ct);
            }
            else
            {
                seg.Eliminado = false;
                seg.UsuarioEliminacion = null;
                seg.FechaEliminacion = null;
                seg.AvanceFisico = request.Fis;
                seg.DetalleSituacional = request.Det.Trim();
                seg.RevisoRiesgos = request.ReviewedRisks;
                seg.ArchivoId = request.ArchivoEvidenciaId ?? seg.ArchivoId;
                seg.UsuarioId = userId;
            }

            // Actualizar hitos cumplidos
            if (request.CompletedHitoIds is { Count: > 0 })
            {
                var hitos = await db.Hitos
                    .Where(h => h.ProyectoGestionId == pg.ProyectoGestionId && request.CompletedHitoIds.Contains(h.HitoId))
                    .ToListAsync(ct);

                foreach (var h in hitos)
                {
                    h.EstadoHito = "Cumplido";
                    h.FechaReal = fechaCorte;

                    var existingLink = await db.SeguimientoHitos
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(sh => sh.SeguimientoSemanalId == seg.SeguimientoSemanalId && sh.HitoId == h.HitoId, ct);
                    if (existingLink is null)
                    {
                        db.SeguimientoHitos.Add(new SeguimientoHito
                        {
                            SeguimientoSemanalId = seg.SeguimientoSemanalId,
                            HitoId = h.HitoId,
                            MarcadoCumplido = true
                        });
                    }
                    else
                    {
                        existingLink.Eliminado = false;
                        existingLink.UsuarioEliminacion = null;
                        existingLink.FechaEliminacion = null;
                        existingLink.MarcadoCumplido = true;
                    }
                }
            }

            // Constancia de revisión semanal de riesgos (A08)
            if (request.ReviewedRisks)
            {
                await UpsertRevisionRiesgoAsync(pg.ProyectoGestionId, fechaCorte, userId, ct);
            }

            // Contraste D3 (SSP vs PNSR_CAPTURA) + emisión de alerta A18 si supera umbral
            tieneDiscrepancia = false;
            if (request.Fis.HasValue && pg.CacheSsp?.AvanceFisicoReal is { } fisSsp)
            {
                var umbralPp = await parameterCache.GetDecimalAsync("contraste.avance_fisico.umbral_discrepancia_pp", 5.0m, ct);
                var eval = reconciliationService.Evaluate(fisSsp, request.Fis.Value, umbralPp);
                tieneDiscrepancia = eval.SuperaUmbral;

                var fuenteSsp = await db.Fuentes.FirstAsync(f => f.Codigo == "SSP", ct);
                var fuenteCap = await db.Fuentes.FirstAsync(f => f.Codigo == "PNSR_CAPTURA", ct);
                var estadoConc = await db.EstadosConciliacion.FirstAsync(e => e.Codigo == eval.EstadoConciliacionCodigo, ct);

                var contraste = await db.ContrastesFuente.FirstOrDefaultAsync(c =>
                    c.ProyectoGestionId == pg.ProyectoGestionId
                    && c.MetricaCodigo == "AVANCE_FISICO"
                    && c.FechaCorte == fechaCorte
                    && c.FuenteIdPrimaria == fuenteSsp.FuenteId
                    && c.FuenteIdSecundaria == fuenteCap.FuenteId, ct);

                if (contraste is null)
                {
                    contraste = new ContrasteFuente
                    {
                        ProyectoGestionId = pg.ProyectoGestionId,
                        MetricaCodigo = "AVANCE_FISICO",
                        FechaCorte = fechaCorte,
                        FuenteIdPrimaria = fuenteSsp.FuenteId,
                        ValorPrimario = fisSsp,
                        FuenteIdSecundaria = fuenteCap.FuenteId,
                        ValorSecundario = request.Fis.Value,
                        UmbralAplicado = umbralPp,
                        EstadoConciliacionId = estadoConc.EstadoConciliacionId
                    };
                    db.ContrastesFuente.Add(contraste);
                    await db.SaveChangesAsync(ct);
                }
                else
                {
                    contraste.ValorPrimario = fisSsp;
                    contraste.ValorSecundario = request.Fis.Value;
                    contraste.UmbralAplicado = umbralPp;
                    contraste.EstadoConciliacionId = estadoConc.EstadoConciliacionId;
                    await db.SaveChangesAsync(ct);
                }

                if (eval.DebeEmitirAlertaA18)
                {
                    var tipoA18 = await db.TiposAlerta.FirstAsync(t => t.Codigo == "A18", ct);
                    var clave = $"A18:{pg.ProyectoGestionId}:C{contraste.ContrasteFuenteId}";
                    var alerta = await db.Alertas.FirstOrDefaultAsync(a => a.ClaveDeduplicacion == clave, ct);
                    if (alerta is null)
                    {
                        db.Alertas.Add(new Alerta
                        {
                            TipoAlertaId = tipoA18.TipoAlertaId,
                            Severidad = "Alta",
                            ProyectoGestionId = pg.ProyectoGestionId,
                            ContrasteFuenteId = contraste.ContrasteFuenteId,
                            Texto = $"SSP ({fisSsp:0.##}%) vs PNSR_CAPTURA ({request.Fis.Value:0.##}%)",
                            Situacion = $"Diferencia de {eval.DiferenciaAbs:0.##} pp (umbral {umbralPp:0.##} pp)",
                            FechaReferencia = fechaCorte,
                            FechaCorte = fechaCorte,
                            ClaveDeduplicacion = clave,
                            Vigente = true
                        });
                    }
                    else if (!alerta.Vigente)
                    {
                        alerta.Vigente = true;
                        alerta.FechaResolucion = null;
                        alerta.Texto = $"SSP ({fisSsp:0.##}%) vs PNSR_CAPTURA ({request.Fis.Value:0.##}%)";
                        alerta.Situacion = $"Diferencia de {eval.DiferenciaAbs:0.##} pp (umbral {umbralPp:0.##} pp)";
                    }
                }
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return new SeguimientoBandejaItemDto(
            cui, pg.NombreCorto ?? cui, pg.UnidadOrganica?.Codigo ?? string.Empty,
            pg.CacheSsp?.EtapaProyecto?.Descripcion ?? string.Empty,
            pg.CacheSsp?.AvanceFisicoReal, seg!.AvanceFisico, seg.FechaCorte,
            true, seg.DetalleSituacional, seg.RevisoRiesgos, tieneDiscrepancia);
    }

    public async Task ConfirmarRevisionRiesgosAsync(string cui, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await UpsertRevisionRiesgoAsync(pg.ProyectoGestionId, fechaCorte, userId, ct);

            // Resolver alerta A08 vigente
            var a08s = await db.Alertas
                .Include(a => a.TipoAlerta)
                .Where(a => a.ProyectoGestionId == pg.ProyectoGestionId && a.Vigente && a.TipoAlerta != null && a.TipoAlerta.Codigo == "A08")
                .ToListAsync(ct);

            foreach (var al in a08s)
            {
                al.Vigente = false;
                al.FechaResolucion = timeProvider.GetUtcNow();
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
    }

    public async Task<IReadOnlyList<ProyeccionMensualDto>> GetProyeccionesMensualesAsync(string cui, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.AsNoTracking().FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        return await db.ProyeccionesMensuales.AsNoTracking()
            .Include(pm => pm.Semanas)
            .Where(pm => pm.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderByDescending(pm => pm.AnioMes)
            .Select(pm => new ProyeccionMensualDto(
                pm.ProyeccionMensualId,
                cui,
                pm.AnioMes,
                pm.AvanceFisicoEsperado,
                pm.DevengadoProyectado,
                pm.FechaRegistro,
                pm.Semanas.OrderBy(s => s.OrdenSemana)
                    .Select(s => new ProyeccionMensualSemanaDto(s.FechaCorteSemanal, s.AvanceFisicoEsperado, s.HitoActividadClave))
                    .ToList()))
            .ToListAsync(ct);
    }

    public async Task<ProyeccionMensualDto> RegistrarProyeccionMensualAsync(
        string cui, ProyeccionMensualRequest request, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.AsNoTracking().FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var ym = request.Ym.Trim();
        ProyeccionMensual? entity = null;

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            entity = await db.ProyeccionesMensuales
                .IgnoreQueryFilters()
                .Include(pm => pm.Semanas)
                .FirstOrDefaultAsync(pm => pm.ProyectoGestionId == pg.ProyectoGestionId && pm.AnioMes == ym, ct);

            if (entity is null)
            {
                entity = new ProyeccionMensual
                {
                    ProyectoGestionId = pg.ProyectoGestionId,
                    AnioMes = ym,
                    AvanceFisicoEsperado = request.Fis,
                    DevengadoProyectado = request.Dev,
                    FechaRegistro = fechaCorte
                };
                db.ProyeccionesMensuales.Add(entity);
                await db.SaveChangesAsync(ct);
            }
            else
            {
                entity.Eliminado = false;
                entity.UsuarioEliminacion = null;
                entity.FechaEliminacion = null;
                entity.AvanceFisicoEsperado = request.Fis;
                entity.DevengadoProyectado = request.Dev;
                entity.FechaRegistro = fechaCorte;

                if (entity.Semanas.Count > 0)
                    db.ProyeccionMensualSemanas.RemoveRange(entity.Semanas);
            }

            byte orden = 1;
            foreach (var sem in request.Semanas)
            {
                db.ProyeccionMensualSemanas.Add(new ProyeccionMensualSemana
                {
                    ProyeccionMensualId = entity.ProyeccionMensualId,
                    FechaCorteSemanal = sem.Fecha,
                    AvanceFisicoEsperado = sem.Fis,
                    HitoActividadClave = (sem.Hito ?? string.Empty).Trim(),
                    OrdenSemana = orden++
                });
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return new ProyeccionMensualDto(
            entity!.ProyeccionMensualId,
            cui,
            entity.AnioMes,
            entity.AvanceFisicoEsperado,
            entity.DevengadoProyectado,
            entity.FechaRegistro,
            request.Semanas.ToList());
    }

    public async Task<IReadOnlyList<CartaFianzaDto>> GetCartasFianzaAsync(string cui, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.AsNoTracking().FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        return await db.CartasFianza.AsNoTracking()
            .Where(cf => cf.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderBy(cf => cf.FechaVencimiento)
            .Select(cf => new CartaFianzaDto(
                cf.CartaFianzaId, cf.TipoCartaFianza, cf.OrigenGarantia,
                cf.EmpresaEmisora, cf.Monto, cf.FechaVencimiento))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CartaFianzaDto>> UpdateCartasFianzaAsync(
        string cui, IReadOnlyDictionary<string, DateOnly> updates, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.AsNoTracking().FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        if (updates.Count > 0)
        {
            var idsMap = new Dictionary<long, DateOnly>();
            foreach (var kv in updates)
            {
                if (!long.TryParse(kv.Key, out var cfId) || cfId <= 0)
                    throw new DomainRuleException("CARTA_FIANZA_INVALIDA", $"El identificador de carta fianza '{kv.Key}' no es válido.");
                idsMap[cfId] = kv.Value;
            }

            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                var cartas = await db.CartasFianza
                    .Where(cf => cf.ProyectoGestionId == pg.ProyectoGestionId && idsMap.Keys.Contains(cf.CartaFianzaId))
                    .ToListAsync(ct);

                if (cartas.Count != idsMap.Count)
                {
                    var found = cartas.Select(c => c.CartaFianzaId).ToHashSet();
                    var missing = idsMap.Keys.First(id => !found.Contains(id));
                    throw new NotFoundException("CartaFianza", missing);
                }

                foreach (var carta in cartas)
                    carta.FechaVencimiento = idsMap[carta.CartaFianzaId];

                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            });
        }

        return await GetCartasFianzaAsync(cui, ct);
    }

    public async Task<IReadOnlyList<ValorizacionDto>> GetValorizacionesAsync(string cui, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.AsNoTracking().FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);
        EnsureProjectAccess(pg);

        return await db.Valorizaciones.AsNoTracking()
            .Where(v => v.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderByDescending(v => v.NumeroValorizacion)
            .Select(v => new ValorizacionDto(
                v.ValorizacionId, v.NumeroValorizacion, v.PeriodoEtiqueta,
                v.Monto, v.EstadoValorizacion, v.FechaPago))
            .ToListAsync(ct);
    }

    private async Task UpsertRevisionRiesgoAsync(long proyectoGestionId, DateOnly fechaCorte, long userId, CancellationToken ct)
    {
        var rev = await db.RevisionesRiesgo
            .FirstOrDefaultAsync(r => r.ProyectoGestionId == proyectoGestionId && r.FechaRevision == fechaCorte, ct);

        if (rev is null)
        {
            db.RevisionesRiesgo.Add(new RevisionRiesgo
            {
                ProyectoGestionId = proyectoGestionId,
                FechaRevision = fechaCorte,
                SinCambios = true,
                UsuarioId = userId
            });
        }
    }

    private async Task EnsureInitialSspPortfolioSyncedAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var syncService = scope.ServiceProvider.GetRequiredService<ISincronizacionService>();
        await syncService.EnsureSspPortfolioSyncedAsync(ct);
    }

    private void EnsureProjectAccess(ProyectoGestion pg)
    {
        if (!currentUser.HasGlobalScope && !currentUser.AllowedUnitIds.Contains(pg.UnidadOrganicaId))
            throw new ForbiddenAccessException($"No tiene acceso al proyecto '{pg.Cui}' por alcance de unidad orgánica.");
    }

    private async Task<List<ProyectoConsolidadoView>> QueryScopedProjectsAsync(CancellationToken ct)
    {
        await EnsureInitialSspPortfolioSyncedAsync(ct);

        var pgQuery = db.ProyectoGestiones.AsNoTracking().AsQueryable();
        if (!currentUser.HasGlobalScope)
        {
            if (currentUser.AllowedUnitIds.Count == 0)
                return [];

            pgQuery = pgQuery.Where(p => currentUser.AllowedUnitIds.Contains(p.UnidadOrganicaId));
        }

        var scopedIds = await pgQuery
            .Select(p => p.ProyectoGestionId)
            .ToListAsync(ct);

        if (scopedIds.Count == 0) return [];

        return await db.ProyectosConsolidados.AsNoTracking()
            .Where(v => scopedIds.Contains(v.ProyectoGestionId))
            .ToListAsync(ct);
    }

    private static string NormalizeEtapaFront(string? codigo, string? descripcion)
    {
        var raw = $"{codigo} {descripcion}".ToUpperInvariant();
        if (raw.Contains("FICHA")) return "Ficha técnica";
        if (raw.Contains("EXPEDIENTE")) return "Expediente técnico";
        if (raw.Contains("DESTRABE") || raw.Contains("SALDO")) return "Destrabe";
        if (raw.Contains("CIERRE") || raw.Contains("LIQUIDAC")) return "Cierre";
        return "Ejecución de obra";
    }

    private static string NormalizeModalidadFront(string? codigo, string? descripcion)
    {
        var raw = $"{codigo} {descripcion}".ToUpperInvariant();
        if (raw.Contains("NUCLEO") || raw.Contains("NÚCLEO")) return "Núcleo ejecutor";
        return "Contrata";
    }

    private static string NormalizeEstadoFront(string? codigo, string? descripcion)
    {
        var raw = $"{codigo} {descripcion}".ToUpperInvariant();
        if (raw.Contains("PARALIZ")) return "Paralizada";
        if (raw.Contains("SUSPEND")) return "Suspendida";
        if (raw.Contains("ELABORAC")) return "En elaboración";
        return "En ejecución";
    }

    private static string FormatDepartmentTitle(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var u = raw.Trim().ToUpperInvariant();
        return u switch
        {
            "ANCASH" or "ÁNCASH" => "Áncash",
            "APURIMAC" or "APURÍMAC" => "Apurímac",
            "HUANUCO" or "HUÁNUCO" => "Huánuco",
            "JUNIN" or "JUNÍN" => "Junín",
            "SAN MARTIN" or "SAN MARTÍN" => "San Martín",
            "MADRE DE DIOS" => "Madre de Dios",
            "LA LIBERTAD" => "La Libertad",
            _ => System.Globalization.CultureInfo.GetCultureInfo("es-PE").TextInfo.ToTitleCase(u.ToLowerInvariant())
        };
    }

    private static string? NormalizeZonaFront(string? raw) =>
        raw?.Trim().ToUpperInvariant() switch
        {
            "COSTA" => "Costa",
            "SELVA" => "Selva",
            "SIERRA" => "Sierra",
            _ => string.IsNullOrWhiteSpace(raw) ? null : raw.Trim()
        };
}
