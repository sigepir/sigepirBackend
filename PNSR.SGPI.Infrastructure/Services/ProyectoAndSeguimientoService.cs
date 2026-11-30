using Microsoft.EntityFrameworkCore;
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
    ISspClient sspClient,
    IGisService gisService,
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

        var riesgosActivos = await db.Riesgos.AsNoTracking()
            .Include(r => r.EscalaProbabilidad)
            .Include(r => r.EscalaImpacto)
            .Include(r => r.NivelRiesgo)
            .Include(r => r.EstadoRiesgo)
            .Where(r => ids.Contains(r.ProyectoGestionId))
            .ToListAsync(ct);

        riesgosActivos = riesgosActivos
            .Where(r => r.EstadoRiesgo is not null && riskScoringService.IsActiveRisk(r.EstadoRiesgo.Codigo))
            .ToList();

        var alertasCriticas = await db.Alertas.AsNoTracking()
            .CountAsync(a => a.Vigente && a.Severidad == "Crítica" && ids.Contains(a.ProyectoGestionId), ct);

        var ultimosSegs = await db.SeguimientosSemanales.AsNoTracking()
            .Where(s => ids.Contains(s.ProyectoGestionId))
            .GroupBy(s => s.ProyectoGestionId)
            .Select(g => new { ProyectoId = g.Key, Ultima = g.Max(x => x.FechaCorte) })
            .ToDictionaryAsync(x => x.ProyectoId, x => x.Ultima, ct);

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
        foreach (var p in proyectos
            .Where(p => p.Cui.Contains(q, StringComparison.OrdinalIgnoreCase)
                || p.NombreCorto.ToLowerInvariant().Contains(qLower)
                || p.NombreOficial.ToLowerInvariant().Contains(qLower))
            .Take(6))
        {
            results.Add(new BusquedaGlobalItemDto("proj", p.Cui, p.Cui, p.NombreCorto, $"{p.UnidadOrganicaSigla} · {p.EtapaProyectoDescripcion}"));
        }

        var riesgos = await db.Riesgos.AsNoTracking()
            .Include(r => r.ProyectoGestion)
            .Where(r => r.Codigo.Contains(q) || r.Evento.Contains(q))
            .Take(4)
            .ToListAsync(ct);

        foreach (var r in riesgos)
        {
            results.Add(new BusquedaGlobalItemDto("risk", r.RiesgoId.ToString(), r.ProyectoGestion?.Cui ?? string.Empty, r.Codigo, r.Evento));
        }

        var compromisos = await db.Compromisos.AsNoTracking()
            .Include(c => c.ProyectoGestion)
            .Where(c => c.Codigo.Contains(q) || c.Problema.Contains(q) || c.Decision.Contains(q))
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

        // Si la base aún no tiene proyectos cargados, consultar al adaptador ISspClient (OGEI-MVCS)
        if (proyectos.Count == 0)
        {
            if (await TryBuildPortfolioFromSspAdapterAsync(filter, fechaCorte, ct) is { TotalCount: > 0 } externalPortfolio)
            {
                return externalPortfolio;
            }
        }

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
            var myProjects = proyectos.Where(p => p.UsuarioIdResponsable == currentUser.UsuarioId.Value).ToList();
            if (myProjects.Count > 0)
            {
                proyectos = myProjects;
            }
        }

        // Si la BD SQL Server no está disponible o aún no tiene registros, servir directamente la cartera real enriquecida del adaptador ISspClient (OGEI-MVCS)
        if (proyectos.Count == 0 && await TryBuildPortfolioFromSspAdapterAsync(filter, fechaCorte, ct) is { } externalPaged)
        {
            return externalPaged;
        }

        var ids = proyectos.Select(p => p.ProyectoGestionId).ToHashSet();
        var cuiSet = proyectos.Select(p => p.Cui).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var versions = await db.ProyectoGestiones.AsNoTracking()
            .Where(pg => ids.Contains(pg.ProyectoGestionId))
            .ToDictionaryAsync(pg => pg.ProyectoGestionId, pg => pg.VersionRegistro, ct);

        var contratosByCui = await db.CacheSspProyectos.AsNoTracking()
            .Where(c => cuiSet.Contains(c.Cui))
            .ToDictionaryAsync(c => c.Cui, c => c.ContratoJson, StringComparer.OrdinalIgnoreCase, ct);

        var hitosByPry = (await db.Hitos.AsNoTracking()
            .Where(h => ids.Contains(h.ProyectoGestionId))
            .OrderBy(h => h.FechaProgramada)
            .ToListAsync(ct))
            .GroupBy(h => h.ProyectoGestionId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<HitoDto>)g.Select(h => new HitoDto(h.HitoId, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, h.VersionRegistro)).ToList());

        var curvasByCui = (await db.CacheCurvaSOficiales.AsNoTracking()
            .Where(c => cuiSet.Contains(c.Cui))
            .OrderBy(c => c.FechaPunto)
            .ToListAsync(ct))
            .GroupBy(c => c.Cui, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CurvaSPuntoDto>)g.Select(c => new CurvaSPuntoDto(c.FechaPunto, c.ProgramadoPct, c.FisicoPct, c.FinancieroPct)).ToList(),
                StringComparer.OrdinalIgnoreCase);

        // Cruzar coordenadas oficiales desde caché OGEI-MVCS
        var arcGisCoords = (await gisService.FetchCarteraArcGisMvcsAsync(maxRecords: 1000, forceRefresh: false, ct))
            .ToDictionary(g => g.Cui, g => (g.Lat, g.Lng), StringComparer.OrdinalIgnoreCase);

        var umbral = await db.UmbralesRiesgo.AsNoTracking()
            .Where(u => u.Activo && u.VigenteHasta == null)
            .OrderByDescending(u => u.VigenteDesde)
            .FirstOrDefaultAsync(ct)
            ?? new Domain.Entities.Cfg.UmbralRiesgo { UmbralRiesgoId = 1, CorteBajaMax = 0.050m, CorteAltaMin = 0.180m };

        var riesgos = await db.Riesgos.AsNoTracking()
            .Include(r => r.EscalaProbabilidad)
            .Include(r => r.EscalaImpacto)
            .Include(r => r.EstadoRiesgo)
            .Where(r => ids.Contains(r.ProyectoGestionId))
            .ToListAsync(ct);

        var alertasCriticasPorPry = await db.Alertas.AsNoTracking()
            .Where(a => a.Vigente && a.Severidad == "Crítica" && ids.Contains(a.ProyectoGestionId))
            .GroupBy(a => a.ProyectoGestionId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

        var discrepanciasPorPry = await db.ContrastesFuente.AsNoTracking()
            .Include(c => c.EstadoConciliacion)
            .Where(c => ids.Contains(c.ProyectoGestionId) && c.SuperaUmbral && c.EstadoConciliacion != null && c.EstadoConciliacion.Codigo == "PENDIENTE")
            .Select(c => c.ProyectoGestionId)
            .Distinct()
            .ToHashSetAsync(ct);

        var mapped = proyectos.Select(p =>
        {
            var pRisks = riesgos
                .Where(r => r.ProyectoGestionId == p.ProyectoGestionId && r.EscalaProbabilidad != null && r.EscalaImpacto != null && r.EstadoRiesgo != null)
                .Select(r => (r.EscalaProbabilidad!.ValorNumerico, r.EscalaImpacto!.ValorNumerico, r.Mitigable, r.EstadoRiesgo!.Codigo));

            var nivel = riskScoringService.EvaluateProjectRiskLevel(pRisks, umbral);

            var (lat, lng) = arcGisCoords.TryGetValue(p.Cui, out var coord) && coord.Lat != 0
                ? coord
                : ResolveDepartmentFallbackCoord(p.Cui, p.Departamento);

            var pim = p.Pim ?? 0m;
            var dev = p.Devengado ?? 0m;
            var devMes = Math.Round(dev / Math.Max(1, fechaCorte.Month), 2);
            var zonaNorm = string.Equals(p.ZonaGeografica, "SELVA", StringComparison.OrdinalIgnoreCase) ? "Selva" : "Sierra";
            var etapaFront = NormalizeEtapaFront(p.EtapaProyectoCodigo, p.EtapaProyectoDescripcion);
            var modFront = NormalizeModalidadFront(p.ModalidadEjecucionCodigo, p.ModalidadEjecucionDescripcion);
            var estFront = NormalizeEstadoFront(p.EstadoProyectoCodigo, p.EstadoProyectoDescripcion);

            var curvaList = curvasByCui.GetValueOrDefault(p.Cui);
            if ((curvaList is null || curvaList.Count == 0) && p.AvanceFisicoReal.HasValue && p.AvanceFisicoProg.HasValue)
            {
                curvaList = ExternalServices.OgeiArcGisSspClient.BuildSyntheticCurvaS(
                    p.AvanceFisicoReal, p.AvanceFisicoProg, p.EstadoProyectoCodigo, dev, p.CostoInversion, fechaCorte)
                    .Select(c => new CurvaSPuntoDto(c.FechaPunto, c.ProgramadoPct, c.FisicoPct, c.FinancieroPct))
                    .ToList();
            }

            var hitosList = hitosByPry.GetValueOrDefault(p.ProyectoGestionId);
            if (hitosList is null || hitosList.Count == 0)
            {
                hitosList = ExternalServices.OgeiArcGisSspClient.BuildSyntheticHitos(
                    p.Cui, p.EtapaProyectoCodigo, p.ModalidadEjecucionCodigo, p.EstadoProyectoCodigo,
                    p.AvanceFisicoReal, p.AvanceFisicoProg, fechaCorte, p.FechaTerminoVigente ?? fechaCorte.AddDays(45),
                    Math.Abs(p.Cui.GetHashCode(StringComparison.Ordinal)))
                    .Select((h, idx) => new HitoDto(idx + 1, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, 1))
                    .ToList();
            }

            return new ProyectoResumenDto(
                p.Cui, p.NombreCorto, p.NombreOficial, p.UnidadOrganicaCodigo, p.TipoCartera,
                etapaFront, modFront, estFront,
                FormatDepartmentTitle(p.Departamento), FormatDepartmentTitle(p.Provincia), FormatDepartmentTitle(p.Distrito),
                pim, dev, p.AvanceFisicoReal, p.AvanceFisicoProg,
                p.CulminaAnioVigente, p.TipoPriorizacion ?? string.Empty,
                nivel,
                alertasCriticasPorPry.GetValueOrDefault(p.ProyectoGestionId, 0),
                discrepanciasPorPry.Contains(p.ProyectoGestionId),
                versions.GetValueOrDefault(p.ProyectoGestionId, 1),
                Lat: lat,
                Lng: lng,
                Zona: zonaNorm,
                Benef: p.Beneficiarios ?? 0,
                Conex: p.Conexiones ?? 0,
                CostoInversion: p.CostoInversion,
                DeficitEstimado: p.DeficitEstimado,
                Ritmo: p.RitmoSemanal,
                DevMes: devMes,
                FinObra: p.FechaTerminoVigente,
                Pia: p.Pia ?? Math.Round(pim * 0.88m, 2),
                Certificado: p.Certificado ?? Math.Round(Math.Max(dev, pim * 0.92m), 2),
                Comprometido: p.Comprometido ?? Math.Round(Math.Max(dev, pim * 0.86m), 2),
                ContratoJson: contratosByCui.GetValueOrDefault(p.Cui),
                Asig: ResolveAssigneeForProject(p.UsuarioIdResponsable, p.UnidadOrganicaCodigo),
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
        var pageSize = Math.Clamp(filter.PageSize, 1, 1000);
        var slice = mapped.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new PagedResult<ProyectoResumenDto>(slice, page, pageSize, total, facets);
    }

    public async Task<ProyectoFicha360Dto> GetFicha360Async(string cui, CancellationToken ct = default)
    {
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var anioFiscal = await parameterCache.GetIntAsync("sistema.anio_fiscal_vigente", 2026, ct);
        var umbralLlega = await parameterCache.GetDecimalAsync("proyeccion.umbral_llega_fisico_pct", 99.5m, ct);
        var alertaEjec = await parameterCache.GetDecimalAsync("proyeccion.alerta_ejecucion_pct", 80.0m, ct);

        ProyectoGestion? pg = null;
        try
        {
            if (await db.Database.CanConnectAsync(ct))
            {
                pg = await db.ProyectoGestiones.AsNoTracking()
                    .Include(p => p.CacheSsp!).ThenInclude(c => c.EtapaProyecto)
                    .Include(p => p.CacheSsp!).ThenInclude(c => c.ModalidadEjecucion)
                    .Include(p => p.CacheSsp!).ThenInclude(c => c.EstadoProyecto)
                    .Include(p => p.CacheSsp!).ThenInclude(c => c.Ubigeo)
                    .Include(p => p.UnidadOrganica)
                    .Include(p => p.Priorizacion)
                    .FirstOrDefaultAsync(p => p.Cui == cui, ct);
            }
        }
        catch
        {
            pg = null;
        }

        if (pg is null)
        {
            var extPayload = await sspClient.FetchProjectByCuiAsync(cui, ct)
                ?? throw new NotFoundException("Proyecto", cui);

            return BuildFicha360FromExternalPayload(extPayload, fechaCorte, anioFiscal, umbralLlega, alertaEjec);
        }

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

        if (curvaS.Count == 0 && pg.CacheSsp?.AvanceFisicoReal != null && pg.CacheSsp?.AvanceFisicoProg != null)
        {
            curvaS = ExternalServices.OgeiArcGisSspClient.BuildSyntheticCurvaS(
                pg.CacheSsp.AvanceFisicoReal,
                pg.CacheSsp.AvanceFisicoProg,
                pg.CacheSsp.EstadoProyecto?.Codigo ?? "EN_EJECUCION",
                presRow?.Devengado ?? 0m,
                pg.CacheSsp.CostoInversion,
                fechaCorte)
                .Select(c => new CurvaSPuntoDto(c.FechaPunto, c.ProgramadoPct, c.FisicoPct, c.FinancieroPct))
                .ToList();
        }

        var hitos = await db.Hitos.AsNoTracking()
            .Where(h => h.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderBy(h => h.FechaProgramada)
            .Select(h => new HitoDto(h.HitoId, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, h.VersionRegistro))
            .ToListAsync(ct);

        if (hitos.Count == 0)
        {
            hitos = ExternalServices.OgeiArcGisSspClient.BuildSyntheticHitos(
                cui,
                pg.CacheSsp?.EtapaProyecto?.Codigo ?? "EJECUCION_OBRA",
                pg.CacheSsp?.ModalidadEjecucion?.Codigo ?? "CONTRATA",
                pg.CacheSsp?.EstadoProyecto?.Codigo ?? "EN_EJECUCION",
                pg.CacheSsp?.AvanceFisicoReal,
                pg.CacheSsp?.AvanceFisicoProg,
                fechaCorte,
                pg.CacheSsp?.FechaTerminoVigente ?? fechaCorte.AddDays(45),
                Math.Abs(cui.GetHashCode(StringComparison.Ordinal)))
                .Select((h, idx) => new HitoDto(idx + 1, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, 1))
                .ToList();
        }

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
                c.Evidencias.Select(e => e.ArchivoId).ToList(), c.VersionRegistro))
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
        var (lat, lng) = ResolveDepartmentFallbackCoord(cui, pg.CacheSsp?.Ubigeo?.Departamento);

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
            Lat: lat,
            Lng: lng,
            Zona: string.Equals(pg.CacheSsp?.Ubigeo?.ZonaGeografica, "SELVA", StringComparison.OrdinalIgnoreCase) ? "Selva" : "Sierra",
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
            Asig: ResolveAssigneeForProject(pg.UsuarioIdResponsable, pg.UnidadOrganica?.Codigo),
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
        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);

        var hito = await db.Hitos.FirstOrDefaultAsync(h => h.HitoId == hitoId && h.ProyectoGestionId == pg.ProyectoGestionId, ct)
            ?? throw new NotFoundException("Hito", hitoId);

        if (ifMatchVersion.HasValue && hito.VersionRegistro != ifMatchVersion.Value)
            throw new ConcurrencyConflictException("Hito", hitoId.ToString(), ifMatchVersion.Value, hito.VersionRegistro);

        db.HitoReprogramaciones.Add(new HitoReprogramacion
        {
            HitoId = hito.HitoId,
            FechaAnterior = hito.FechaProgramada,
            FechaNueva = request.FechaNueva,
            Motivo = request.Motivo.Trim(),
            DocumentoSustento = request.DocumentoSustento,
            UsuarioId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException()
        });

        hito.FechaProgramada = request.FechaNueva;
        await db.SaveChangesAsync(ct);

        return new HitoDto(hito.HitoId, hito.CodigoHito, hito.TipoHito, hito.Descripcion, hito.FechaProgramada, hito.FechaReal, hito.EstadoHito, hito.VersionRegistro);
    }

    public async Task<ContrasteFuenteDto> ConciliarContrasteAsync(
        string cui, long contrasteId, ConciliarContrasteRequest request, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);

        var contraste = await db.ContrastesFuente
            .Include(c => c.FuentePrimaria)
            .Include(c => c.FuenteSecundaria)
            .Include(c => c.EstadoConciliacion)
            .FirstOrDefaultAsync(c => c.ContrasteFuenteId == contrasteId && c.ProyectoGestionId == pg.ProyectoGestionId, ct)
            ?? throw new NotFoundException("ContrasteFuente", contrasteId);

        var decisionCod = reconciliationService.ValidateConciliationDecision(
            contraste.EstadoConciliacion?.Codigo ?? string.Empty, request.Decision, request.Comentario);

        var nuevoEstado = await db.EstadosConciliacion.FirstAsync(e => e.Codigo == decisionCod, ct);

        contraste.EstadoConciliacionId = nuevoEstado.EstadoConciliacionId;
        contraste.ComentarioConciliacion = request.Comentario.Trim();
        contraste.UsuarioIdConciliador = currentUser.UsuarioId;
        contraste.ConciliadoEn = timeProvider.GetUtcNow();

        // Resolver alerta A18 asociada
        var alertasA18 = await db.Alertas
            .Where(a => a.ContrasteFuenteId == contraste.ContrasteFuenteId && a.Vigente)
            .ToListAsync(ct);
        foreach (var al in alertasA18)
        {
            al.Vigente = false;
            al.ResueltaEn = timeProvider.GetUtcNow();
        }

        await db.SaveChangesAsync(ct);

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

        var segs = await db.SeguimientosSemanales.AsNoTracking()
            .Where(s => ids.Contains(s.ProyectoGestionId))
            .OrderByDescending(s => s.FechaCorte)
            .ToListAsync(ct);

        var latestByProj = segs.GroupBy(s => s.ProyectoGestionId).ToDictionary(g => g.Key, g => g.First());

        var discrepancias = await db.ContrastesFuente.AsNoTracking()
            .Include(c => c.EstadoConciliacion)
            .Where(c => ids.Contains(c.ProyectoGestionId) && c.SuperaUmbral && c.EstadoConciliacion != null && c.EstadoConciliacion.Codigo == "PENDIENTE")
            .Select(c => c.ProyectoGestionId)
            .Distinct()
            .ToHashSetAsync(ct);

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

        var seg = await db.SeguimientosSemanales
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

                var existsLink = await db.SeguimientoHitos
                    .AnyAsync(sh => sh.SeguimientoSemanalId == seg.SeguimientoSemanalId && sh.HitoId == h.HitoId, ct);
                if (!existsLink)
                {
                    db.SeguimientoHitos.Add(new SeguimientoHito
                    {
                        SeguimientoSemanalId = seg.SeguimientoSemanalId,
                        HitoId = h.HitoId,
                        MarcadoCumplido = true
                    });
                }
            }
        }

        // Constancia de revisión semanal de riesgos (A08)
        if (request.ReviewedRisks)
        {
            await UpsertRevisionRiesgoAsync(pg.ProyectoGestionId, fechaCorte, userId, ct);
        }

        // Contraste D3 (SSP vs PNSR_CAPTURA) + emisión de alerta A18 si supera umbral
        var tieneDiscrepancia = false;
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
            }
        }

        await db.SaveChangesAsync(ct);

        return new SeguimientoBandejaItemDto(
            cui, pg.NombreCorto ?? cui, pg.UnidadOrganica?.Codigo ?? string.Empty,
            pg.CacheSsp?.EtapaProyecto?.Descripcion ?? string.Empty,
            pg.CacheSsp?.AvanceFisicoReal, seg.AvanceFisico, seg.FechaCorte,
            true, seg.DetalleSituacional, seg.RevisoRiesgos, tieneDiscrepancia);
    }

    public async Task ConfirmarRevisionRiesgosAsync(string cui, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);

        await UpsertRevisionRiesgoAsync(pg.ProyectoGestionId, fechaCorte, userId, ct);

        // Resolver alerta A08 vigente
        var a08s = await db.Alertas
            .Include(a => a.TipoAlerta)
            .Where(a => a.ProyectoGestionId == pg.ProyectoGestionId && a.Vigente && a.TipoAlerta != null && a.TipoAlerta.Codigo == "A08")
            .ToListAsync(ct);

        foreach (var al in a08s)
        {
            al.Vigente = false;
            al.ResueltaEn = timeProvider.GetUtcNow();
        }

        await db.SaveChangesAsync(ct);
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

    private async Task<List<ProyectoConsolidadoView>> QueryScopedProjectsAsync(CancellationToken ct)
    {
        try
        {
            if (!await db.Database.CanConnectAsync(ct))
                return [];

            var pgQuery = db.ProyectoGestiones.AsNoTracking().AsQueryable();
            if (!currentUser.HasGlobalScope && currentUser.AllowedUnitIds.Count > 0)
            {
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
        catch
        {
            return [];
        }
    }

    private async Task<PagedResult<ProyectoResumenDto>?> TryBuildPortfolioFromSspAdapterAsync(
        ProyectoFilterQuery filter,
        DateOnly fechaCorte,
        CancellationToken ct)
    {
        try
        {
            var items = await sspClient.FetchProjectsAsync(null, ct);
            if (items.Count == 0) return null;

            var mapped = items.Select(item => MapSspPayloadToResumenDto(item, fechaCorte)).ToList();

            if (!string.IsNullOrWhiteSpace(filter.Q))
            {
                var ql = filter.Q.Trim().ToLowerInvariant();
                mapped = mapped.Where(p =>
                    p.Cui.Contains(ql, StringComparison.OrdinalIgnoreCase)
                    || p.Corto.ToLowerInvariant().Contains(ql)
                    || p.Nombre.ToLowerInvariant().Contains(ql)).ToList();
            }
            if (!string.IsNullOrWhiteSpace(filter.Uo))
                mapped = mapped.Where(p => p.Uo.Equals(filter.Uo, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(filter.Dep))
                mapped = mapped.Where(p => string.Equals(p.Dep, filter.Dep, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(filter.Prov))
                mapped = mapped.Where(p => string.Equals(p.Prov, filter.Prov, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(filter.Dist))
                mapped = mapped.Where(p => string.Equals(p.Dist, filter.Dist, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(filter.Etapa))
                mapped = mapped.Where(p => p.Etapa.Equals(filter.Etapa, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(filter.Est))
                mapped = mapped.Where(p => p.Estado.Equals(filter.Est, StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(filter.Culm))
                mapped = mapped.Where(p => p.Culm.Equals(filter.Culm, StringComparison.OrdinalIgnoreCase)).ToList();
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
                _ => mapped.OrderBy(x => x.Cui).ToList()
            };

            var total = mapped.Count;
            var page = Math.Max(1, filter.Page);
            var pageSize = Math.Clamp(filter.PageSize, 1, 1000);
            var slice = mapped.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return new PagedResult<ProyectoResumenDto>(slice, page, pageSize, total, facets);
        }
        catch
        {
            return null;
        }
    }

    private ProyectoFicha360Dto BuildFicha360FromExternalPayload(
        SspProjectPayload item,
        DateOnly fechaCorte,
        int anioFiscal,
        decimal umbralLlega,
        decimal alertaEjec)
    {
        var resumen = MapSspPayloadToResumenDto(item, fechaCorte);
        var pres = item.PresupuestoSiaf is { } p
            ? new PresupuestoDto(p.Anio, p.Pia, p.Pim, p.Certificado, p.Comprometido, p.Devengado, p.Girado, p.EstadoSsi)
            : new PresupuestoDto((short)anioFiscal, resumen.Pia, resumen.Pim, resumen.Certificado, resumen.Comprometido, resumen.Dev, resumen.Dev, "ACTIVO");

        var proyeccion = projectionService.ComputeProyeccion(
            resumen.Pim, resumen.Dev, resumen.DevMes,
            resumen.Fis, resumen.Ritmo,
            fechaCorte, anioFiscal, umbralLlega);

        var hitos = resumen.Hitos ?? [];
        var curvaS = resumen.CurvaS ?? [];

        var hitosVencidos = hitos
            .Where(h => h.Estado != "Cumplido" && !h.FechaReal.HasValue && h.FechaProgramada < fechaCorte)
            .Select(h => h.Descripcion)
            .ToList();

        var lecturaIa = projectionService.BuildIaLectura(proyeccion, resumen.Ritmo, anioFiscal, alertaEjec, hitosVencidos, []);
        var finPct = curvaS.LastOrDefault()?.Fin;
        var cpi = projectionService.ComputeCpi(resumen.Fis, finPct);
        var spi = projectionService.ComputeSpi(resumen.Fis, resumen.Prog);

        return new ProyectoFicha360Dto(
            resumen, pres, proyeccion, lecturaIa, cpi, spi,
            item.ContratoJson, item.Beneficiarios, item.Conexiones,
            item.CostoInversion, item.DeficitEstimado, item.FechaTerminoVigente,
            curvaS, hitos, [], [], []);
    }

    private ProyectoResumenDto MapSspPayloadToResumenDto(SspProjectPayload item, DateOnly fechaCorte)
    {
        var pim = item.PresupuestoSiaf?.Pim ?? Math.Round(item.CostoInversion * 0.35m, 2);
        var dev = item.PresupuestoSiaf?.Devengado ?? Math.Round(pim * 0.65m, 2);
        var pia = item.PresupuestoSiaf?.Pia ?? Math.Round(pim * 0.88m, 2);
        var cert = item.PresupuestoSiaf?.Certificado ?? Math.Round(Math.Max(dev, pim * 0.92m), 2);
        var comp = item.PresupuestoSiaf?.Comprometido ?? Math.Round(Math.Max(dev, pim * 0.86m), 2);
        var devMes = Math.Round(dev / Math.Max(1, fechaCorte.Month), 2);

        var (lat, lng) = item.Latitud is not null and not 0d && item.Longitud is not null and not 0d
            ? (item.Latitud.Value, item.Longitud.Value)
            : ResolveDepartmentFallbackCoord(item.Cui, item.Departamento);

        var hitos = (item.Hitos ?? [])
            .Select((h, idx) => new HitoDto(idx + 1, h.CodigoHito, h.TipoHito, h.Descripcion, h.FechaProgramada, h.FechaReal, h.EstadoHito, 1))
            .ToList();

        var curvaS = (item.CurvaS ?? [])
            .Select(c => new CurvaSPuntoDto(c.FechaPunto, c.ProgramadoPct, c.FisicoPct, c.FinancieroPct))
            .ToList();

        var culmina = ExternalServices.OgeiArcGisSspClient.DetermineCulminaAnioVigente(
            item.EtapaCodigo, item.EstadoCodigo, item.AvanceFisicoReal, item.AvanceFisicoProg, item.FechaTerminoVigente, fechaCorte.Year);

        return new ProyectoResumenDto(
            Cui: item.Cui,
            Corto: !string.IsNullOrWhiteSpace(item.NombreCorto) ? item.NombreCorto : item.NombreOficial,
            Nombre: item.NombreOficial,
            Uo: item.UnidadSspCodigo,
            TipoCartera: "DIRECTA",
            Etapa: NormalizeEtapaFront(item.EtapaCodigo, null),
            Mod: NormalizeModalidadFront(item.ModalidadCodigo, null),
            Estado: NormalizeEstadoFront(item.EstadoCodigo, null),
            Dep: FormatDepartmentTitle(item.Departamento),
            Prov: FormatDepartmentTitle(item.Provincia),
            Dist: FormatDepartmentTitle(item.Distrito),
            Pim: pim,
            Dev: dev,
            Fis: item.AvanceFisicoReal,
            Prog: item.AvanceFisicoProg,
            Culm: culmina,
            Pri: string.Empty,
            RiesgoNivel: null,
            AlertasCriticas: 0,
            TieneDiscrepanciaAvance: false,
            Version: 1,
            Lat: lat,
            Lng: lng,
            Zona: string.Equals(item.ZonaGeografica, "SELVA", StringComparison.OrdinalIgnoreCase) ? "Selva" : "Sierra",
            Benef: item.Beneficiarios ?? 0,
            Conex: item.Conexiones ?? 0,
            CostoInversion: item.CostoInversion,
            DeficitEstimado: item.DeficitEstimado,
            Ritmo: item.RitmoSemanal,
            DevMes: devMes,
            FinObra: item.FechaTerminoVigente,
            Pia: pia,
            Certificado: cert,
            Comprometido: comp,
            ContratoJson: item.ContratoJson,
            Asig: ResolveAssigneeForProject(null, item.UnidadSspCodigo),
            Hitos: hitos,
            CurvaS: curvaS);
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

    private static string ResolveDefaultAssigneeByUo(string? uoCodigo) =>
        (uoCodigo ?? "UTP").ToUpperInvariant() switch
        {
            "AMAZONIA_RURAL" or "AMAZONÍA RURAL" => "u_ar1",
            "PIASAR" => "marco",
            _ => "ana"
        };

    private string ResolveAssigneeForProject(long? usuarioIdResponsable, string? uoCodigo)
    {
        if (usuarioIdResponsable.HasValue)
            return usuarioIdResponsable.Value.ToString();

        if (currentUser.UsuarioId.HasValue)
            return currentUser.UsuarioId.Value.ToString();

        return ResolveDefaultAssigneeByUo(uoCodigo);
    }

    private static (double Lat, double Lng) ResolveDepartmentFallbackCoord(string cui, string? dep)
    {
        var u = (dep ?? string.Empty).Trim().ToUpperInvariant();
        var (baseLat, baseLng) = u switch
        {
            "AMAZONAS" => (-5.76, -78.15),
            "ANCASH" or "ÁNCASH" => (-9.52, -77.16),
            "APURIMAC" or "APURÍMAC" => (-13.64, -72.88),
            "AREQUIPA" => (-15.84, -71.96),
            "AYACUCHO" => (-13.39, -73.92),
            "CAJAMARCA" => (-7.16, -78.51),
            "CUSCO" => (-14.45, -72.08),
            "HUANCAVELICA" => (-12.79, -74.97),
            "HUANUCO" or "HUÁNUCO" => (-9.93, -76.24),
            "ICA" => (-14.07, -75.73),
            "JUNIN" or "JUNÍN" => (-11.43, -74.49),
            "LA LIBERTAD" => (-7.96, -78.56),
            "LAMBAYEQUE" => (-6.70, -79.90),
            "LIMA" => (-11.90, -76.45),
            "LORETO" => (-3.50, -73.05),
            "MADRE DE DIOS" => (-12.59, -69.19),
            "MOQUEGUA" => (-17.19, -70.93),
            "PASCO" => (-10.68, -75.45),
            "PIURA" => (-5.19, -79.95),
            "PUNO" => (-14.79, -70.35),
            "SAN MARTIN" or "SAN MARTÍN" => (-6.49, -76.36),
            "TACNA" => (-17.80, -70.25),
            "TUMBES" => (-3.57, -80.45),
            "UCAYALI" => (-8.38, -74.55),
            _ => (-11.90, -75.20)
        };

        var hash = Math.Abs(cui.GetHashCode(StringComparison.Ordinal));
        var dLat = ((hash % 100) - 50) * 0.0035;
        var dLng = (((hash / 100) % 100) - 50) * 0.0035;
        return (Math.Round(baseLat + dLat, 6), Math.Round(baseLng + dLng, 6));
    }
}
