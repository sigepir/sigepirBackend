using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Domain.ValueObjects;
using PNSR.SGPI.Infrastructure.Persistence;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Implementación del servicio GIS que combina:
/// 1) Los proyectos, riesgos activos (matriz 5x5), alertas y priorización de la BD local (SQL Server).
/// 2) La georreferenciación oficial (Latitud/Longitud WGS84 EPSG:4326), Ubigeo, CCPP, conexiones de agua/UBS
///    y ejecución presupuestal SIAF desde los servicios ArcGIS REST de OGEI-MVCS (portalgis.vivienda.gob.pe):
///    - OGEI/Mapa_Inversiones_MEF/MapServer/0 (388 proyectos activos del PNSR con PIA, PIM, Cert, Comp, Dev, Girado y Coordenadas)
///    - OGEI/Mapa_Proyectos_PIP_MVCS/MapServer/0 (Maestro de 6,489 proyectos del PNSR con Ubigeo CCPP, modalidad y beneficiarios)
/// 3) Fallback a GeoInvierte MEF (ws.mineco.gob.pe) y centroides departamentales/provinciales cuando un proyecto
///    en estudio o recién creado aún no tiene punto GPS en OGEI.
/// </summary>
public sealed class GisArcGisService(
    ApplicationDbContext db,
    IHttpClientFactory httpClientFactory,
    IMemoryCache memoryCache,
    IParameterCache parameterCache,
    RiskScoringService riskScoringService,
    TimeProvider timeProvider,
    ILogger<GisArcGisService> logger) : IGisService
{
    public const string PortalGisMvcsBaseUrl = "https://portalgis.vivienda.gob.pe/servergis/rest/services/";
    public const string GeoInvierteMefBaseUrl = "https://ws.mineco.gob.pe/server/rest/services/";

    private const string MapaInversionesMefLayerPath = "OGEI/Mapa_Inversiones_MEF/MapServer/0/query";
    private const string MapaProyectosPipMvcsLayerPath = "OGEI/Mapa_Proyectos_PIP_MVCS/MapServer/0/query";
    private const string GeoInvierteLayerPath = "cartografia_pip_georef_edicion_lectura/MapServer/0/query";

    private const string CacheKeyArcGisCartera = "gis:arcgis:mvcs:pnsr:cartera";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(4);

    // Centroides departamentales de respaldo (WGS84) para proyectos de semilla o en ficha técnica sin punto GPS
    private static readonly IReadOnlyDictionary<string, (double Lat, double Lng)> DepartmentCentroids =
        new Dictionary<string, (double Lat, double Lng)>(StringComparer.OrdinalIgnoreCase)
        {
            ["AMAZONAS"] = (-5.76, -78.15),
            ["ANCASH"] = (-9.52, -77.16),
            ["APURIMAC"] = (-13.64, -72.88),
            ["AREQUIPA"] = (-15.84, -71.96),
            ["AYACUCHO"] = (-13.39, -73.92),
            ["CAJAMARCA"] = (-7.16, -78.51),
            ["CUSCO"] = (-14.45, -72.08),
            ["HUANCAVELICA"] = (-12.79, -74.97),
            ["HUANUCO"] = (-9.93, -76.24),
            ["ICA"] = (-14.07, -75.73),
            ["JUNIN"] = (-11.43, -74.49),
            ["LA LIBERTAD"] = (-7.96, -78.56),
            ["LAMBAYEQUE"] = (-6.70, -79.90),
            ["LIMA"] = (-11.90, -76.45),
            ["LORETO"] = (-3.50, -73.05),
            ["MADRE DE DIOS"] = (-12.59, -69.19),
            ["MOQUEGUA"] = (-17.19, -70.93),
            ["PASCO"] = (-10.68, -75.45),
            ["PIURA"] = (-5.19, -79.95),
            ["PUNO"] = (-14.79, -70.35),
            ["SAN MARTIN"] = (-6.49, -76.36),
            ["TACNA"] = (-17.80, -70.25),
            ["TUMBES"] = (-3.57, -80.45),
            ["UCAYALI"] = (-8.38, -74.55)
        };

    public async Task<GisMapaResumenResponse> GetProyectosRiesgosPuntosAsync(
        GisFilterQuery filter,
        CancellationToken ct = default)
    {
        var fechaCorte = await parameterCache.GetDateAsync("sistema.fecha_corte", DateOnly.FromDateTime(DateTime.UtcNow), ct);

        // 1. Obtener los proyectos gestionados en SQL Server + riesgos activos + alertas
        var localPoints = await BuildLocalManagedPointsAsync(ct);

        // 2. Si la base local solo tiene las semillas o si existen CUIs reales, enriquecer con la capa ArcGIS OGEI-MVCS en caché
        var arcGisLookup = await GetCachedArcGisCarteraDictionaryAsync(forceRefresh: false, ct);

        var mergedPoints = new List<GisProyectoRiesgoPointDto>(localPoints.Count);
        foreach (var pt in localPoints)
        {
            if (arcGisLookup.TryGetValue(pt.Cui, out var arcGisPt))
            {
                // Enriquecer punto local con las coordenadas oficiales y metadatos OGEI-MVCS manteniendo los riesgos/UO locales
                mergedPoints.Add(pt with
                {
                    CodigoSnip = arcGisPt.CodigoSnip ?? pt.CodigoSnip,
                    IdProyectoSsp = arcGisPt.IdProyectoSsp ?? pt.IdProyectoSsp,
                    Lat = arcGisPt.Lat != 0 ? arcGisPt.Lat : pt.Lat,
                    Lng = arcGisPt.Lng != 0 ? arcGisPt.Lng : pt.Lng,
                    FuenteCoordenada = arcGisPt.Lat != 0 ? "ARCGIS_OGEI_MVCS" : pt.FuenteCoordenada,
                    SubEstadoArcGis = arcGisPt.SubEstadoArcGis,
                    Ubigeo = arcGisPt.Ubigeo ?? pt.Ubigeo,
                    UbigeoCentroPoblado = arcGisPt.UbigeoCentroPoblado,
                    CentroPoblado = arcGisPt.CentroPoblado,
                    ConexionesAguaNuevas = arcGisPt.ConexionesAguaNuevas,
                    ConexionesAlcantarilladoUbs = arcGisPt.ConexionesAlcantarilladoUbs,
                    UrlSspDashboard = arcGisPt.UrlSspDashboard,
                    UrlSspAyudaMemoriaPdf = arcGisPt.UrlSspAyudaMemoriaPdf,
                    FechaActualizacionArcGis = arcGisPt.FechaActualizacionArcGis
                });
            }
            else
            {
                mergedPoints.Add(pt);
            }
        }

        // Aplicar filtros solicitados por el desarrollador GIS
        var filtered = ApplyFilters(mergedPoints, filter);

        return new GisMapaResumenResponse(
            FechaCorte: fechaCorte,
            TotalProyectosGeorreferenciados: filtered.Count,
            TotalCriticos: filtered.Count(p => p.RiskLevel == "CRÍTICO"),
            TotalAltos: filtered.Count(p => p.RiskLevel == "ALTA"),
            TotalModerados: filtered.Count(p => p.RiskLevel == "MODERADA"),
            TotalBajos: filtered.Count(p => p.RiskLevel == "BAJA"),
            TotalSinRiesgo: filtered.Count(p => string.IsNullOrEmpty(p.RiskLevel)),
            Puntos: filtered);
    }

    public async Task<GeoJsonFeatureCollectionDto> GetProyectosRiesgosGeoJsonAsync(
        GisFilterQuery filter,
        CancellationToken ct = default)
    {
        var resumen = await GetProyectosRiesgosPuntosAsync(filter, ct);
        var features = resumen.Puntos.Select(ToGeoJsonFeature).ToList();

        var counts = new Dictionary<string, int>
        {
            ["CRÍTICO"] = resumen.TotalCriticos,
            ["ALTA"] = resumen.TotalAltos,
            ["MODERADA"] = resumen.TotalModerados,
            ["BAJA"] = resumen.TotalBajos,
            ["SIN_RIESGO"] = resumen.TotalSinRiesgo
        };

        return new GeoJsonFeatureCollectionDto(
            Type: "FeatureCollection",
            Metadata: new GeoJsonMetadataDto(
                Title: "PNSR SGPI — Capa Georreferenciada de Proyectos y Riesgos (WGS84 / EPSG:4326)",
                Crs: "EPSG:4326",
                FechaCorte: resumen.FechaCorte,
                GeneratedAtUtc: timeProvider.GetUtcNow(),
                TotalFeatures: features.Count,
                CountsByRiskLevel: counts),
            Features: features);
    }

    public async Task<GisProyectoRiesgoPointDto?> GetProyectoGeorreferenciaByCuiAsync(
        string cui,
        bool refreshFromArcGis = false,
        CancellationToken ct = default)
    {
        var trimmed = (cui ?? string.Empty).Trim();
        if (!Cui.TryCreate(trimmed, out _)) return null;

        // 1. Verificar si está en los proyectos gestionados locales
        var localList = await BuildLocalManagedPointsAsync(ct, specificCui: trimmed);
        var localPt = localList.FirstOrDefault();

        // 2. Consultar en directo los servicios ArcGIS REST de OGEI-MVCS (Mapa_Inversiones_MEF + Mapa_Proyectos_PIP_MVCS)
        var arcGisPt = await QuerySingleCuiFromArcGisAsync(trimmed, ct);

        if (localPt is not null && arcGisPt is not null)
        {
            return localPt with
            {
                CodigoSnip = arcGisPt.CodigoSnip ?? localPt.CodigoSnip,
                IdProyectoSsp = arcGisPt.IdProyectoSsp ?? localPt.IdProyectoSsp,
                Lat = arcGisPt.Lat != 0 ? arcGisPt.Lat : localPt.Lat,
                Lng = arcGisPt.Lng != 0 ? arcGisPt.Lng : localPt.Lng,
                FuenteCoordenada = arcGisPt.FuenteCoordenada,
                SubEstadoArcGis = arcGisPt.SubEstadoArcGis,
                Ubigeo = arcGisPt.Ubigeo ?? localPt.Ubigeo,
                UbigeoCentroPoblado = arcGisPt.UbigeoCentroPoblado,
                CentroPoblado = arcGisPt.CentroPoblado,
                ConexionesAguaNuevas = arcGisPt.ConexionesAguaNuevas ?? localPt.ConexionesAguaNuevas,
                ConexionesAlcantarilladoUbs = arcGisPt.ConexionesAlcantarilladoUbs ?? localPt.ConexionesAlcantarilladoUbs,
                ConexionesTotales = arcGisPt.ConexionesTotales ?? localPt.ConexionesTotales,
                UrlSspDashboard = arcGisPt.UrlSspDashboard,
                UrlSspAyudaMemoriaPdf = arcGisPt.UrlSspAyudaMemoriaPdf,
                FechaActualizacionArcGis = arcGisPt.FechaActualizacionArcGis
            };
        }

        return arcGisPt ?? localPt;
    }

    public async Task<IReadOnlyList<GisProyectoRiesgoPointDto>> FetchCarteraArcGisMvcsAsync(
        int maxRecords = 500,
        bool forceRefresh = false,
        CancellationToken ct = default)
    {
        var dict = await GetCachedArcGisCarteraDictionaryAsync(forceRefresh, ct);

        // Si el proyecto existe también en la BD local de riesgos del PNSR, cruzar su semáforo de riesgo actual
        var localPoints = await BuildLocalManagedPointsAsync(ct);
        var localByCui = localPoints.ToDictionary(p => p.Cui, StringComparer.OrdinalIgnoreCase);

        var list = dict.Values
            .Take(Math.Clamp(maxRecords, 1, 2000))
            .Select(arc =>
            {
                if (!localByCui.TryGetValue(arc.Cui, out var loc))
                    return arc;

                return arc with
                {
                    Uo = loc.Uo,
                    UoLabel = loc.UoLabel,
                    RiskLevel = loc.RiskLevel,
                    SeveridadSemaforo = loc.SeveridadSemaforo,
                    ColorHex = loc.ColorHex,
                    MaxPuntajeRiesgo = loc.MaxPuntajeRiesgo,
                    ActiveRiskCount = loc.ActiveRiskCount,
                    CriticalRiskCount = loc.CriticalRiskCount,
                    HighRiskCount = loc.HighRiskCount,
                    AlertasCriticasCount = loc.AlertasCriticasCount,
                    Priorizado = loc.Priorizado,
                    CulminaAnioVigente = loc.CulminaAnioVigente,
                    AvanceFisicoPct = loc.AvanceFisicoPct ?? arc.AvanceFisicoPct,
                    AvanceProgramadoPct = loc.AvanceProgramadoPct
                };
            })
            .ToList();

        return list;
    }

    public GisCapasCatalogoResponse GetCatalogoCapasOficiales()
    {
        var capas = new List<GisCapaExternaConfigDto>
        {
            new(
                Id: "pnsr-cartera-activa-mef-ssp",
                Titulo: "Cartera Activa PNSR (Ejecución Presupuestal SIAF + Coordenadas SSP)",
                Entidad: "MVCS - OGEI (PortalGIS)",
                ServiceUrl: $"{PortalGisMvcsBaseUrl}OGEI/Mapa_Inversiones_MEF/MapServer",
                LayerId: 0,
                QueryUrlJson: $"{PortalGisMvcsBaseUrl}{MapaInversionesMefLayerPath}?where=programa%3D'PNSR'&outFields=*&returnGeometry=true&outSR=4326&f=json",
                QueryUrlGeoJson: $"{PortalGisMvcsBaseUrl}{MapaInversionesMefLayerPath}?where=programa%3D'PNSR'&outFields=*&returnGeometry=true&outSR=4326&f=geojson",
                FiltroWherePnsr: "programa='PNSR'",
                CampoLlaveCui: "producto_proyecto",
                ProyeccionWkid: "EPSG:4326",
                Descripcion: "Vista consolidada diaria (corte T-1) de los ~388 proyectos activos del PNSR con PIA, PIM, Certificado, Comprometido Anual, Devengado, Girado, Costo Actualizado, Conexiones nuevas de Agua/UBS, links a Ayuda Memoria SSP y coordenadas WGS84.",
                CamposPrincipales:
                [
                    "producto_proyecto", "id_proyecto", "producto_proyecto_nombre", "programa",
                    "departamento", "provincia", "distrito", "etapa", "estado", "subestado",
                    "monto_pia", "monto_pim", "monto_certificado", "monto_comprometido_anual",
                    "monto_devengado", "monto_girado", "montoactualizadopip",
                    "cnx_nuevas_agua", "cnx_nuevas_alcantarillado_dse",
                    "coord_longitud", "coord_latitud", "url_ssp", "url_pdf", "fecha_proceso"
                ]),
            new(
                Id: "pnsr-maestro-proyectos-pip",
                Titulo: "Maestro Histórico de Proyectos PNSR (Centros Poblados, Modalidad y Beneficiarios)",
                Entidad: "MVCS - OGEI (PortalGIS)",
                ServiceUrl: $"{PortalGisMvcsBaseUrl}OGEI/Mapa_Proyectos_PIP_MVCS/MapServer",
                LayerId: 0,
                QueryUrlJson: $"{PortalGisMvcsBaseUrl}{MapaProyectosPipMvcsLayerPath}?where=programa%3D'PNSR'&outFields=*&returnGeometry=true&outSR=4326&f=json",
                QueryUrlGeoJson: $"{PortalGisMvcsBaseUrl}{MapaProyectosPipMvcsLayerPath}?where=programa%3D'PNSR'&outFields=*&returnGeometry=true&outSR=4326&f=geojson",
                FiltroWherePnsr: "programa='PNSR'",
                CampoLlaveCui: "codigo_unico",
                ProyeccionWkid: "EPSG:4326",
                Descripcion: "Maestro completo de inversiones del PNSR (~6,489 proyectos) con Ubigeo distrital (6 dígitos), Ubigeo de Centro Poblado (10 dígitos), Nombre del Centro Poblado (nom_ccpp), Modalidad (Contrata / Núcleo Ejecutor), Población Beneficiada y Coordenadas WGS84.",
                CamposPrincipales:
                [
                    "codigo_unico", "codigo_snip", "idproyecto_ssp", "programa", "ambito",
                    "ubigeo", "ubigeo_ccpp", "nom_dep", "nom_prov", "nom_dist", "nom_ccpp",
                    "nombre_proyecto", "modalidad_financiamiento", "costo_proyecto",
                    "poblacion_beneficiada", "nro_conexiones_nuevas_agua", "nro_conexiones_nuevas_ubs",
                    "tipo_proyecto", "estado", "sub_estado", "coordx", "coordy", "fecha_actualizacion_etl"
                ]),
            new(
                Id: "pnsr-obras-paralizadas-mvcs",
                Titulo: "Proyectos PIP y Obras Paralizadas MVCS",
                Entidad: "MVCS - OGEI (PortalGIS)",
                ServiceUrl: $"{PortalGisMvcsBaseUrl}OGEI/Mapa_Proyectos_PIP_MVCS/MapServer",
                LayerId: 1,
                QueryUrlJson: $"{PortalGisMvcsBaseUrl}OGEI/Mapa_Proyectos_PIP_MVCS/MapServer/1/query?where=programa%3D'PNSR'&outFields=*&returnGeometry=true&outSR=4326&f=json",
                QueryUrlGeoJson: $"{PortalGisMvcsBaseUrl}OGEI/Mapa_Proyectos_PIP_MVCS/MapServer/1/query?where=programa%3D'PNSR'&outFields=*&returnGeometry=true&outSR=4326&f=geojson",
                FiltroWherePnsr: "programa='PNSR'",
                CampoLlaveCui: "codigo_unico",
                ProyeccionWkid: "EPSG:4326",
                Descripcion: "Subcapa focalizada en proyectos y obras con estado paralizado o con saldos de obra en destrabe.",
                CamposPrincipales:
                [
                    "codigo_unico", "nom_ccpp", "estado", "sub_estado", "tipo_saldos", "estado_saldos", "coordx", "coordy"
                ]),
            new(
                Id: "mef-geoinvierte-cartografia",
                Titulo: "GeoInvierte MEF — Cartografía de Inversiones Públicas (Respaldo por CUI)",
                Entidad: "MEF - DGPMI (GeoInvierte)",
                ServiceUrl: $"{GeoInvierteMefBaseUrl}cartografia_pip_georef_edicion_lectura/MapServer",
                LayerId: 0,
                QueryUrlJson: $"{GeoInvierteMefBaseUrl}{GeoInvierteLayerPath}?where=COD_UNICO%3D2303142&outFields=*&returnGeometry=true&outSR=4326&f=json",
                QueryUrlGeoJson: $"{GeoInvierteMefBaseUrl}{GeoInvierteLayerPath}?where=COD_UNICO%3D2303142&outFields=*&returnGeometry=true&outSR=4326&f=geojson",
                FiltroWherePnsr: "COD_UNICO={CUI}",
                CampoLlaveCui: "COD_UNICO",
                ProyeccionWkid: "EPSG:4326",
                Descripcion: "Servicio oficial del Banco de Inversiones del MEF para consulta puntual de coordenadas (X, Y) y Ubigeo (IDDPTO, IDPROV, IDDIST) cuando un proyecto aún no figura en el servidor de OGEI-MVCS.",
                CamposPrincipales:
                [
                    "COD_UNICO", "CODIGO_PRO", "NOMBRE_PRO", "IDDPTO", "IDPROV", "IDDIST",
                    "DEPARTAMEN", "PROVINCIA", "DISTRITO", "NOMBRE_LOC", "X", "Y", "MONTO", "DEVENGUE", "PIM_ANUAL", "DEV_ANUAL"
                ])
        };

        var simbologia = new Dictionary<string, string>
        {
            ["CRÍTICO"] = "#7A0712",
            ["ALTA"] = "#DF1021",
            ["MODERADA"] = "#E9A21F",
            ["BAJA"] = "#2E9B62",
            ["SIN_RIESGO"] = "#7F8FA6"
        };

        return new GisCapasCatalogoResponse(
            ServidorArcGisMvcsBaseUrl: PortalGisMvcsBaseUrl,
            ServidorArcGisMefBaseUrl: GeoInvierteMefBaseUrl,
            CapasOficiales: capas,
            SimbologiaSemaforoRiesgos: simbologia);
    }

    // =========================================================================
    // MÉTODOS PRIVADOS: CONSTRUCCIÓN DE PUNTOS LOCALES Y CONSULTA ARCGIS
    // =========================================================================

    private async Task<List<GisProyectoRiesgoPointDto>> BuildLocalManagedPointsAsync(
        CancellationToken ct,
        string? specificCui = null)
    {
        try
        {
            if (!await db.Database.CanConnectAsync(ct))
                return [];

            var query = db.ProyectosConsolidados.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(specificCui))
                query = query.Where(p => p.Cui == specificCui);

            var proyectos = await query.ToListAsync(ct);
            if (proyectos.Count == 0) return [];

            var ids = proyectos.Select(p => p.ProyectoGestionId).ToHashSet();

            var umbral = await db.UmbralesRiesgo.AsNoTracking()
                .Where(u => u.Activo && u.VigenteHasta == null)
                .OrderByDescending(u => u.VigenteDesde)
                .FirstOrDefaultAsync(ct)
                ?? new Domain.Entities.Cfg.UmbralRiesgo { UmbralRiesgoId = 1, CorteBajaMax = 0.050m, CorteAltaMin = 0.180m };

            var riesgos = await db.Riesgos.AsNoTracking()
                .Include(r => r.EscalaProbabilidad)
                .Include(r => r.EscalaImpacto)
                .Include(r => r.NivelRiesgo)
                .Include(r => r.EstadoRiesgo)
                .Where(r => ids.Contains(r.ProyectoGestionId))
                .ToListAsync(ct);

            var alertasCriticasPorPry = await db.Alertas.AsNoTracking()
                .Where(a => a.Vigente && a.Severidad == "Crítica" && ids.Contains(a.ProyectoGestionId))
                .GroupBy(a => a.ProyectoGestionId)
                .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

            var list = new List<GisProyectoRiesgoPointDto>(proyectos.Count);

            foreach (var p in proyectos)
            {
                var pActiveRisks = riesgos
                    .Where(r => r.ProyectoGestionId == p.ProyectoGestionId
                                && r.EscalaProbabilidad != null
                                && r.EscalaImpacto != null
                                && r.EstadoRiesgo != null
                                && riskScoringService.IsActiveRisk(r.EstadoRiesgo.Codigo))
                    .ToList();

                var tuples = pActiveRisks.Select(r => (
                    r.EscalaProbabilidad!.ValorNumerico,
                    r.EscalaImpacto!.ValorNumerico,
                    r.Mitigable,
                    r.EstadoRiesgo!.Codigo));

                var nivel = riskScoringService.EvaluateProjectRiskLevel(tuples, umbral);
                var maxScore = pActiveRisks.Count > 0 ? pActiveRisks.Max(r => r.PuntajeCalculado) : 0m;
                var critCount = pActiveRisks.Count(r => r.NivelRiesgo?.Codigo == "CRITICO" || (!r.Mitigable && r.PuntajeCalculado >= umbral.CorteAltaMin));
                var highCount = pActiveRisks.Count(r => r.NivelRiesgo?.Codigo == "ALTA" || r.PuntajeCalculado >= umbral.CorteAltaMin);

                var (lat, lng, fuenteCoord) = ResolveFallbackCoordinates(p.Cui, p.Departamento);
                var (semaforo, hex) = MapRiskSemaforoAndColor(nivel);

                var pim = p.Pim ?? 0m;
                var dev = p.Devengado ?? 0m;
                var ejecPct = pim > 0m ? Math.Round((dev / pim) * 100m, 2) : 0m;

                list.Add(new GisProyectoRiesgoPointDto(
                    Cui: p.Cui,
                    CodigoSnip: null,
                    IdProyectoSsp: null,
                    Corto: p.NombreCorto,
                    Nombre: p.NombreOficial,
                    Uo: p.UnidadOrganicaCodigo,
                    UoLabel: FormatUoLabel(p.UnidadOrganicaCodigo, p.UnidadOrganicaSigla),
                    Etapa: p.EtapaProyectoDescripcion,
                    Modalidad: p.ModalidadEjecucionDescripcion,
                    Estado: p.EstadoProyectoDescripcion,
                    SubEstadoArcGis: p.EstadoSsi,
                    Ubigeo: p.CodigoUbigeo,
                    UbigeoCentroPoblado: null,
                    CentroPoblado: p.NombreCorto,
                    Dep: p.Departamento ?? string.Empty,
                    Prov: p.Provincia ?? string.Empty,
                    Dist: p.Distrito ?? string.Empty,
                    Zona: p.ZonaGeografica ?? "SIERRA",
                    Lat: lat,
                    Lng: lng,
                    FuenteCoordenada: fuenteCoord,
                    RiskLevel: nivel,
                    SeveridadSemaforo: semaforo,
                    ColorHex: hex,
                    MaxPuntajeRiesgo: maxScore,
                    ActiveRiskCount: pActiveRisks.Count,
                    CriticalRiskCount: critCount,
                    HighRiskCount: highCount,
                    AlertasCriticasCount: alertasCriticasPorPry.GetValueOrDefault(p.ProyectoGestionId, 0),
                    Pia: p.Pia ?? 0m,
                    Pim: pim,
                    Certificado: p.Certificado ?? 0m,
                    ComprometidoAnual: p.Comprometido ?? 0m,
                    Devengado: dev,
                    Girado: dev,
                    EjecucionFinancieraPct: ejecPct,
                    CostoInversionActualizado: p.CostoInversion,
                    AvanceFisicoPct: p.AvanceFisicoReal,
                    AvanceProgramadoPct: p.AvanceFisicoProg,
                    CulminaAnioVigente: p.CulminaAnioVigente,
                    Priorizado: p.TipoPriorizacion ?? string.Empty,
                    Beneficiarios: p.Beneficiarios,
                    ConexionesAguaNuevas: null,
                    ConexionesAlcantarilladoUbs: null,
                    ConexionesTotales: p.Conexiones,
                    UrlSspDashboard: null,
                    UrlSspAyudaMemoriaPdf: null,
                    FechaActualizacionArcGis: null));
            }

            return list;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo consultar la BD local para puntos GIS; retornando lista vacía local.");
            return [];
        }
    }

    private async Task<IReadOnlyDictionary<string, GisProyectoRiesgoPointDto>> GetCachedArcGisCarteraDictionaryAsync(
        bool forceRefresh,
        CancellationToken ct)
    {
        if (!forceRefresh && memoryCache.TryGetValue<IReadOnlyDictionary<string, GisProyectoRiesgoPointDto>>(CacheKeyArcGisCartera, out var cached) && cached is not null)
        {
            return cached;
        }

        var result = new Dictionary<string, GisProyectoRiesgoPointDto>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var client = httpClientFactory.CreateClient("PortalGisMvcsClient");

            // 1) Consultar Cartera Activa Presupuestal del PNSR en OGEI/Mapa_Inversiones_MEF (~388 proyectos en 1 llamada)
            var invUrl = $"{MapaInversionesMefLayerPath}?where={Uri.EscapeDataString("programa='PNSR'")}&outFields=*&returnGeometry=true&outSR=4326&resultRecordCount=1000&f=json";
            using var invDoc = await client.GetFromJsonAsync<JsonDocument>(invUrl, ct);

            if (invDoc is not null && invDoc.RootElement.TryGetProperty("features", out var features) && features.ValueKind == JsonValueKind.Array)
            {
                foreach (var feat in features.EnumerateArray())
                {
                    var pt = ParseMapaInversionesFeature(feat);
                    if (pt is not null)
                    {
                        result[pt.Cui] = pt;
                    }
                }
            }

            // 2) Enriquecer con Maestro PIP (nom_ccpp, ubigeo, modalidad, población beneficiada) para los CUIs activos
            if (result.Count > 0)
            {
                var pipUrl = $"{MapaProyectosPipMvcsLayerPath}?where={Uri.EscapeDataString("programa='PNSR' AND flag_gestion_2021_2026=1")}&outFields=codigo_unico,codigo_snip,idproyecto_ssp,ubigeo,ubigeo_ccpp,nom_ccpp,modalidad_financiamiento,poblacion_beneficiada,nro_conexiones_nuevas_agua,nro_conexiones_nuevas_ubs,coordx,coordy,fecha_actualizacion_etl&returnGeometry=false&resultRecordCount=2000&f=json";
                using var pipDoc = await client.GetFromJsonAsync<JsonDocument>(pipUrl, ct);
                if (pipDoc is not null && pipDoc.RootElement.TryGetProperty("features", out var pipFeatures) && pipFeatures.ValueKind == JsonValueKind.Array)
                {
                    foreach (var feat in pipFeatures.EnumerateArray())
                    {
                        if (!feat.TryGetProperty("attributes", out var attr)) continue;
                        var cui = ReadString(attr, "codigo_unico");
                        if (string.IsNullOrWhiteSpace(cui) || !result.TryGetValue(cui, out var existing)) continue;

                        var ccpp = ReadString(attr, "nom_ccpp");
                        var modRaw = ReadString(attr, "modalidad_financiamiento");
                        var benef = (int?)ReadDecimal(attr, "poblacion_beneficiada");

                        result[cui] = existing with
                        {
                            CodigoSnip = ReadString(attr, "codigo_snip") ?? existing.CodigoSnip,
                            Ubigeo = ReadString(attr, "ubigeo") ?? existing.Ubigeo,
                            UbigeoCentroPoblado = ReadString(attr, "ubigeo_ccpp") ?? existing.UbigeoCentroPoblado,
                            CentroPoblado = !string.IsNullOrWhiteSpace(ccpp) ? ccpp : existing.CentroPoblado,
                            Corto = !string.IsNullOrWhiteSpace(ccpp) ? ToTitleCaseShort(ccpp) : existing.Corto,
                            Modalidad = NormalizeModalidad(modRaw, existing.Modalidad),
                            Beneficiarios = benef is > 0 ? benef : existing.Beneficiarios
                        };
                    }
                }
            }

            if (result.Count > 0)
            {
                memoryCache.Set<IReadOnlyDictionary<string, GisProyectoRiesgoPointDto>>(CacheKeyArcGisCartera, result, CacheDuration);
                logger.LogInformation("Caché GIS OGEI-MVCS hidratado con {Count} proyectos georreferenciados del PNSR.", result.Count);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo hidratar la cartera GIS desde portalgis.vivienda.gob.pe; operando con datos locales.");
        }

        return result;
    }

    private async Task<GisProyectoRiesgoPointDto?> QuerySingleCuiFromArcGisAsync(string cui, CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("PortalGisMvcsClient");

            // 1. Buscar en Mapa_Inversiones_MEF (trae presupuesto SIAF 2026 + coordenadas)
            var invUrl = $"{MapaInversionesMefLayerPath}?where={Uri.EscapeDataString($"producto_proyecto={cui}")}&outFields=*&returnGeometry=true&outSR=4326&f=json";
            using var invDoc = await client.GetFromJsonAsync<JsonDocument>(invUrl, ct);
            GisProyectoRiesgoPointDto? pt = null;

            if (invDoc is not null
                && invDoc.RootElement.TryGetProperty("features", out var invFeatures)
                && invFeatures.ValueKind == JsonValueKind.Array
                && invFeatures.GetArrayLength() > 0)
            {
                pt = ParseMapaInversionesFeature(invFeatures[0]);
            }

            // 2. Buscar en Mapa_Proyectos_PIP_MVCS (trae Centro Poblado, Ubigeo 6 y 10 dígitos, SNIP, Modalidad y Beneficiarios)
            var pipUrl = $"{MapaProyectosPipMvcsLayerPath}?where={Uri.EscapeDataString($"codigo_unico='{cui}'")}&outFields=*&returnGeometry=true&outSR=4326&f=json";
            using var pipDoc = await client.GetFromJsonAsync<JsonDocument>(pipUrl, ct);

            if (pipDoc is not null
                && pipDoc.RootElement.TryGetProperty("features", out var pipFeatures)
                && pipFeatures.ValueKind == JsonValueKind.Array
                && pipFeatures.GetArrayLength() > 0)
            {
                var pipPt = ParseMapaProyectosPipFeature(pipFeatures[0]);
                if (pipPt is not null)
                {
                    if (pt is null)
                    {
                        pt = pipPt;
                    }
                    else
                    {
                        pt = pt with
                        {
                            CodigoSnip = pipPt.CodigoSnip ?? pt.CodigoSnip,
                            IdProyectoSsp = pipPt.IdProyectoSsp ?? pt.IdProyectoSsp,
                            Corto = !string.IsNullOrWhiteSpace(pipPt.CentroPoblado) ? ToTitleCaseShort(pipPt.CentroPoblado) : pt.Corto,
                            CentroPoblado = pipPt.CentroPoblado ?? pt.CentroPoblado,
                            Ubigeo = pipPt.Ubigeo ?? pt.Ubigeo,
                            UbigeoCentroPoblado = pipPt.UbigeoCentroPoblado,
                            Modalidad = pipPt.Modalidad,
                            Beneficiarios = pipPt.Beneficiarios ?? pt.Beneficiarios,
                            Lat = pt.Lat != 0 ? pt.Lat : pipPt.Lat,
                            Lng = pt.Lng != 0 ? pt.Lng : pipPt.Lng
                        };
                    }
                }
            }

            if (pt is not null && pt.Lat != 0 && pt.Lng != 0)
                return pt;

            // 3. Fallback a GeoInvierte MEF (ws.mineco.gob.pe) si no estaba en OGEI-MVCS
            var mefClient = httpClientFactory.CreateClient("GeoInvierteMefClient");
            var geoUrl = $"{GeoInvierteLayerPath}?where={Uri.EscapeDataString($"COD_UNICO={cui}")}&outFields=*&returnGeometry=false&f=json";
            using var geoDoc = await mefClient.GetFromJsonAsync<JsonDocument>(geoUrl, ct);

            if (geoDoc is not null
                && geoDoc.RootElement.TryGetProperty("features", out var geoFeatures)
                && geoFeatures.ValueKind == JsonValueKind.Array
                && geoFeatures.GetArrayLength() > 0)
            {
                return ParseGeoInvierteFeature(geoFeatures[0]);
            }

            return pt;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error consultando ArcGIS externo para CUI {Cui}", cui);
            return null;
        }
    }

    private static GisProyectoRiesgoPointDto? ParseMapaInversionesFeature(JsonElement feat)
    {
        if (!feat.TryGetProperty("attributes", out var attr)) return null;

        var cuiInt = ReadLong(attr, "producto_proyecto");
        var cui = cuiInt > 0 ? cuiInt.ToString(CultureInfo.InvariantCulture) : ReadString(attr, "producto_proyecto");
        if (string.IsNullOrWhiteSpace(cui) || !Cui.TryCreate(cui, out _)) return null;

        var lat = ReadDouble(attr, "coord_latitud");
        var lng = ReadDouble(attr, "coord_longitud");

        if ((lat == 0 || lng == 0) && feat.TryGetProperty("geometry", out var geom) && geom.ValueKind == JsonValueKind.Object)
        {
            if (lng == 0) lng = ReadDouble(geom, "x");
            if (lat == 0) lat = ReadDouble(geom, "y");
        }

        var dep = ReadString(attr, "departamento") ?? string.Empty;
        var prov = ReadString(attr, "provincia") ?? string.Empty;
        var dist = ReadString(attr, "distrito") ?? string.Empty;

        var fuenteCoord = "ARCGIS_OGEI_MVCS";
        if (lat == 0 || lng == 0)
        {
            (lat, lng, fuenteCoord) = ResolveFallbackCoordinates(cui, dep);
        }

        var pia = ReadDecimal(attr, "monto_pia");
        var pim = ReadDecimal(attr, "monto_pim");
        var cert = ReadDecimal(attr, "monto_certificado");
        var comp = ReadDecimal(attr, "monto_comprometido_anual");
        var dev = ReadDecimal(attr, "monto_devengado");
        var gir = ReadDecimal(attr, "monto_girado");
        var costoAct = ReadDecimal(attr, "montoactualizadopip");
        var ejecPct = pim > 0m ? Math.Round((dev / pim) * 100m, 2) : 0m;

        var cnxAgua = (int)ReadDecimal(attr, "cnx_nuevas_agua");
        var cnxUbs = (int)ReadDecimal(attr, "cnx_nuevas_alcantarillado_dse");
        var fechaEpoch = ReadLong(attr, "fecha_proceso");
        DateTimeOffset? fechaAct = fechaEpoch > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(fechaEpoch) : null;

        var nombre = ReadString(attr, "producto_proyecto_nombre") ?? $"Proyecto {cui}";
        var etapaRaw = ReadString(attr, "etapa") ?? "Ejecución de obra";
        var estadoRaw = ReadString(attr, "estado") ?? "En ejecución";
        var subEstadoRaw = ReadString(attr, "subestado");
        var zona = IsAmazoniaDepartment(dep) ? "SELVA" : "SIERRA";
        var uo = InferUnidadOperativa(dep);

        return new GisProyectoRiesgoPointDto(
            Cui: cui,
            CodigoSnip: null,
            IdProyectoSsp: ReadLong(attr, "id_proyecto") is > 0 and var idp ? idp.ToString(CultureInfo.InvariantCulture) : null,
            Corto: !string.IsNullOrWhiteSpace(dist) ? ToTitleCaseShort(dist) : cui,
            Nombre: nombre,
            Uo: uo,
            UoLabel: FormatUoLabel(uo, uo),
            Etapa: NormalizeEtapa(etapaRaw),
            Modalidad: "Contrata",
            Estado: NormalizeEstado(estadoRaw, subEstadoRaw),
            SubEstadoArcGis: subEstadoRaw,
            Ubigeo: null,
            UbigeoCentroPoblado: null,
            CentroPoblado: null,
            Dep: dep,
            Prov: prov,
            Dist: dist,
            Zona: zona,
            Lat: lat,
            Lng: lng,
            FuenteCoordenada: fuenteCoord,
            RiskLevel: null,
            SeveridadSemaforo: "SIN_RIESGO",
            ColorHex: "#7F8FA6",
            MaxPuntajeRiesgo: 0m,
            ActiveRiskCount: 0,
            CriticalRiskCount: 0,
            HighRiskCount: 0,
            AlertasCriticasCount: 0,
            Pia: pia,
            Pim: pim,
            Certificado: cert,
            ComprometidoAnual: comp,
            Devengado: dev,
            Girado: gir,
            EjecucionFinancieraPct: ejecPct,
            CostoInversionActualizado: costoAct,
            AvanceFisicoPct: null,
            AvanceProgramadoPct: null,
            CulminaAnioVigente: "Duda",
            Priorizado: string.Empty,
            Beneficiarios: null,
            ConexionesAguaNuevas: cnxAgua,
            ConexionesAlcantarilladoUbs: cnxUbs,
            ConexionesTotales: cnxAgua + cnxUbs,
            UrlSspDashboard: ReadString(attr, "url_ssp"),
            UrlSspAyudaMemoriaPdf: ReadString(attr, "url_pdf"),
            FechaActualizacionArcGis: fechaAct);
    }

    private static GisProyectoRiesgoPointDto? ParseMapaProyectosPipFeature(JsonElement feat)
    {
        if (!feat.TryGetProperty("attributes", out var attr)) return null;

        var cui = ReadString(attr, "codigo_unico");
        if (string.IsNullOrWhiteSpace(cui) || !Cui.TryCreate(cui, out _)) return null;

        var lat = ReadDouble(attr, "coordy");
        var lng = ReadDouble(attr, "coordx");
        if ((lat == 0 || lng == 0) && feat.TryGetProperty("geometry", out var geom) && geom.ValueKind == JsonValueKind.Object)
        {
            if (lng == 0) lng = ReadDouble(geom, "x");
            if (lat == 0) lat = ReadDouble(geom, "y");
        }

        var dep = ReadString(attr, "nom_dep") ?? string.Empty;
        var prov = ReadString(attr, "nom_prov") ?? string.Empty;
        var dist = ReadString(attr, "nom_dist") ?? string.Empty;
        var ccpp = ReadString(attr, "nom_ccpp");

        var fuenteCoord = "ARCGIS_OGEI_MVCS";
        if (lat == 0 || lng == 0)
        {
            (lat, lng, fuenteCoord) = ResolveFallbackCoordinates(cui, dep);
        }

        var cnxAgua = (int)ReadDecimal(attr, "nro_conexiones_nuevas_agua");
        var cnxUbs = (int)ReadDecimal(attr, "nro_conexiones_nuevas_ubs");
        var benef = (int)ReadDecimal(attr, "poblacion_beneficiada");
        var costo = ReadDecimal(attr, "costo_proyecto");
        var fechaEpoch = ReadLong(attr, "fecha_actualizacion_etl");
        DateTimeOffset? fechaAct = fechaEpoch > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(fechaEpoch) : null;

        var zona = IsAmazoniaDepartment(dep) ? "SELVA" : "SIERRA";
        var uo = InferUnidadOperativa(dep);

        return new GisProyectoRiesgoPointDto(
            Cui: cui,
            CodigoSnip: ReadString(attr, "codigo_snip"),
            IdProyectoSsp: ReadString(attr, "idproyecto_ssp"),
            Corto: !string.IsNullOrWhiteSpace(ccpp) ? ToTitleCaseShort(ccpp) : ToTitleCaseShort(dist),
            Nombre: ReadString(attr, "nombre_proyecto") ?? $"Proyecto {cui}",
            Uo: uo,
            UoLabel: FormatUoLabel(uo, uo),
            Etapa: NormalizeEtapa(ReadString(attr, "tipo_proyecto")),
            Modalidad: NormalizeModalidad(ReadString(attr, "modalidad_financiamiento"), "Contrata"),
            Estado: NormalizeEstado(ReadString(attr, "estado"), ReadString(attr, "sub_estado")),
            SubEstadoArcGis: ReadString(attr, "sub_estado"),
            Ubigeo: ReadString(attr, "ubigeo"),
            UbigeoCentroPoblado: ReadString(attr, "ubigeo_ccpp"),
            CentroPoblado: ccpp,
            Dep: dep,
            Prov: prov,
            Dist: dist,
            Zona: zona,
            Lat: lat,
            Lng: lng,
            FuenteCoordenada: fuenteCoord,
            RiskLevel: null,
            SeveridadSemaforo: "SIN_RIESGO",
            ColorHex: "#7F8FA6",
            MaxPuntajeRiesgo: 0m,
            ActiveRiskCount: 0,
            CriticalRiskCount: 0,
            HighRiskCount: 0,
            AlertasCriticasCount: 0,
            Pia: 0m,
            Pim: 0m,
            Certificado: 0m,
            ComprometidoAnual: 0m,
            Devengado: 0m,
            Girado: 0m,
            EjecucionFinancieraPct: 0m,
            CostoInversionActualizado: costo,
            AvanceFisicoPct: null,
            AvanceProgramadoPct: null,
            CulminaAnioVigente: "Duda",
            Priorizado: string.Empty,
            Beneficiarios: benef > 0 ? benef : null,
            ConexionesAguaNuevas: cnxAgua,
            ConexionesAlcantarilladoUbs: cnxUbs,
            ConexionesTotales: cnxAgua + cnxUbs,
            UrlSspDashboard: null,
            UrlSspAyudaMemoriaPdf: null,
            FechaActualizacionArcGis: fechaAct);
    }

    private static GisProyectoRiesgoPointDto? ParseGeoInvierteFeature(JsonElement feat)
    {
        if (!feat.TryGetProperty("attributes", out var attr)) return null;

        var cui = ReadString(attr, "COD_UNICO");
        if (string.IsNullOrWhiteSpace(cui) || !Cui.TryCreate(cui, out _)) return null;

        var lat = ReadDouble(attr, "Y");
        var lng = ReadDouble(attr, "X");
        var dep = ReadString(attr, "DEPARTAMEN") ?? string.Empty;
        var prov = ReadString(attr, "PROVINCIA") ?? string.Empty;
        var dist = ReadString(attr, "DISTRITO") ?? string.Empty;
        var loc = ReadString(attr, "NOMBRE_LOC");
        var pim = ReadDecimal(attr, "PIM_ANUAL");
        var dev = ReadDecimal(attr, "DEV_ANUAL");
        var costo = ReadDecimal(attr, "MONTO");
        var ejecPct = pim > 0m ? Math.Round((dev / pim) * 100m, 2) : 0m;
        var zona = IsAmazoniaDepartment(dep) ? "SELVA" : "SIERRA";
        var uo = InferUnidadOperativa(dep);

        return new GisProyectoRiesgoPointDto(
            Cui: cui,
            CodigoSnip: ReadString(attr, "CODIGO_PRO"),
            IdProyectoSsp: null,
            Corto: !string.IsNullOrWhiteSpace(loc) ? ToTitleCaseShort(loc) : ToTitleCaseShort(dist),
            Nombre: ReadString(attr, "NOMBRE_PRO") ?? $"Proyecto {cui}",
            Uo: uo,
            UoLabel: FormatUoLabel(uo, uo),
            Etapa: "Ejecución de obra",
            Modalidad: "Contrata",
            Estado: ReadString(attr, "DDV_ESTADO") ?? "ACTIVO",
            SubEstadoArcGis: ReadString(attr, "ESTADO_SIT"),
            Ubigeo: ReadString(attr, "IDDIST"),
            UbigeoCentroPoblado: ReadString(attr, "ID_CCPP"),
            CentroPoblado: loc,
            Dep: dep,
            Prov: prov,
            Dist: dist,
            Zona: zona,
            Lat: lat,
            Lng: lng,
            FuenteCoordenada: "ARCGIS_GEOINVIERTE_MEF",
            RiskLevel: null,
            SeveridadSemaforo: "SIN_RIESGO",
            ColorHex: "#7F8FA6",
            MaxPuntajeRiesgo: 0m,
            ActiveRiskCount: 0,
            CriticalRiskCount: 0,
            HighRiskCount: 0,
            AlertasCriticasCount: 0,
            Pia: 0m,
            Pim: pim,
            Certificado: 0m,
            ComprometidoAnual: 0m,
            Devengado: dev,
            Girado: dev,
            EjecucionFinancieraPct: ejecPct,
            CostoInversionActualizado: costo,
            AvanceFisicoPct: ReadDecimal(attr, "avance"),
            AvanceProgramadoPct: null,
            CulminaAnioVigente: "Duda",
            Priorizado: string.Empty,
            Beneficiarios: null,
            ConexionesAguaNuevas: null,
            ConexionesAlcantarilladoUbs: null,
            ConexionesTotales: null,
            UrlSspDashboard: null,
            UrlSspAyudaMemoriaPdf: null,
            FechaActualizacionArcGis: null);
    }

    private static List<GisProyectoRiesgoPointDto> ApplyFilters(
        IEnumerable<GisProyectoRiesgoPointDto> source,
        GisFilterQuery filter)
    {
        var query = source;

        if (!filter.IncluirSinCoordenadas)
            query = query.Where(p => p.Lat != 0 && p.Lng != 0);

        if (!string.IsNullOrWhiteSpace(filter.Uo))
            query = query.Where(p => p.Uo.Equals(filter.Uo.Trim(), StringComparison.OrdinalIgnoreCase)
                                     || p.UoLabel.Equals(filter.Uo.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.NivelRiesgo))
        {
            var niv = filter.NivelRiesgo.Trim().ToUpperInvariant();
            query = niv switch
            {
                "ALTOS" => query.Where(p => p.RiskLevel is "CRÍTICO" or "ALTA"),
                "CRIT" or "CRITICO" or "CRÍTICO" => query.Where(p => p.RiskLevel == "CRÍTICO"),
                _ => query.Where(p => string.Equals(p.RiskLevel, filter.NivelRiesgo.Trim(), StringComparison.OrdinalIgnoreCase))
            };
        }

        if (!string.IsNullOrWhiteSpace(filter.Severidad))
            query = query.Where(p => p.SeveridadSemaforo.Equals(filter.Severidad.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Dep))
            query = query.Where(p => p.Dep.Equals(filter.Dep.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Prov))
            query = query.Where(p => p.Prov.Equals(filter.Prov.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Dist))
            query = query.Where(p => p.Dist.Equals(filter.Dist.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Etapa))
            query = query.Where(p => p.Etapa.Contains(filter.Etapa.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Estado))
            query = query.Where(p => p.Estado.Contains(filter.Estado.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Priorizado))
        {
            var pri = filter.Priorizado.Trim();
            query = pri.Equals("todos", StringComparison.OrdinalIgnoreCase)
                ? query.Where(p => !string.IsNullOrEmpty(p.Priorizado))
                : query.Where(p => p.Priorizado.Equals(pri, StringComparison.OrdinalIgnoreCase));
        }

        if (filter.SoloConRiesgos)
            query = query.Where(p => p.ActiveRiskCount > 0);

        return query.ToList();
    }

    private static GeoJsonFeatureDto ToGeoJsonFeature(GisProyectoRiesgoPointDto pt)
    {
        GeoJsonPointGeometryDto? geom = (pt.Lat != 0 && pt.Lng != 0)
            ? new GeoJsonPointGeometryDto("Point", [pt.Lng, pt.Lat])
            : null;

        return new GeoJsonFeatureDto(
            Type: "Feature",
            Id: pt.Cui,
            Geometry: geom,
            Properties: pt);
    }

    private static (double Lat, double Lng, string Fuente) ResolveFallbackCoordinates(string cui, string? departamento)
    {
        if (!string.IsNullOrWhiteSpace(departamento) && DepartmentCentroids.TryGetValue(departamento.Trim(), out var deptCoord))
        {
            // Desplazamiento determinístico leve basado en el CUI para evitar superposición exacta sobre el centroide departamental
            var hash = Math.Abs(cui.GetHashCode(StringComparison.Ordinal));
            var dLat = ((hash % 100) - 50) * 0.004;
            var dLng = (((hash / 100) % 100) - 50) * 0.004;
            return (Math.Round(deptCoord.Lat + dLat, 6), Math.Round(deptCoord.Lng + dLng, 6), "CENTROIDE_DEPARTAMENTAL");
        }

        return (-9.19, -75.0152, "CENTROIDE_NACIONAL");
    }

    private static (string Semaforo, string ColorHex) MapRiskSemaforoAndColor(string? riskLevel) =>
        riskLevel switch
        {
            "CRÍTICO" => ("CRITICO_ROJO", "#7A0712"),
            "ALTA" => ("ALTO_ROJO", "#DF1021"),
            "MODERADA" => ("MEDIO_AMARILLO", "#E9A21F"),
            "BAJA" => ("BAJO_VERDE", "#2E9B62"),
            _ => ("SIN_RIESGO", "#7F8FA6")
        };

    private static string FormatUoLabel(string codigo, string? sigla) =>
        codigo.ToUpperInvariant() switch
        {
            "AMAZONIA_RURAL" or "AMAZONÍA RURAL" => "AMAZONÍA RURAL",
            "PIASAR" => "PIASAR",
            "UTP" => "UTP",
            _ => !string.IsNullOrWhiteSpace(sigla) ? sigla : codigo
        };

    private static bool IsAmazoniaDepartment(string? dep) =>
        dep is not null && (
            dep.Equals("LORETO", StringComparison.OrdinalIgnoreCase) ||
            dep.Equals("AMAZONAS", StringComparison.OrdinalIgnoreCase) ||
            dep.Equals("UCAYALI", StringComparison.OrdinalIgnoreCase) ||
            dep.Equals("SAN MARTIN", StringComparison.OrdinalIgnoreCase) ||
            dep.Equals("SAN MARTÍN", StringComparison.OrdinalIgnoreCase) ||
            dep.Equals("MADRE DE DIOS", StringComparison.OrdinalIgnoreCase));

    private static string InferUnidadOperativa(string? dep) =>
        IsAmazoniaDepartment(dep) ? "AMAZONIA_RURAL" : "UTP";

    private static string NormalizeEtapa(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Ejecución de obra";
        var u = raw.Trim().ToUpperInvariant();
        if (u.Contains("EXPEDIENTE")) return "Expediente técnico";
        if (u.Contains("PERFIL") || u.Contains("PRE INV") || u.Contains("FICHA")) return "Ficha técnica";
        if (u.Contains("SALDO") || u.Contains("DESTRABE")) return "Destrabe";
        return "Ejecución de obra";
    }

    private static string NormalizeModalidad(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var u = raw.Trim().ToUpperInvariant();
        if (u.Contains("NUCLEO") || u.Contains("NÚCLEO")) return "Núcleo ejecutor";
        return "Contrata";
    }

    private static string NormalizeEstado(string? estadoRaw, string? subEstadoRaw)
    {
        var combined = $"{estadoRaw} {subEstadoRaw}".ToUpperInvariant();
        if (combined.Contains("PARALIZ")) return "Paralizada";
        if (combined.Contains("SUSPEND")) return "Suspendida";
        if (combined.Contains("ELABORAC") || combined.Contains("ACTOS PREVIOS") || combined.Contains("SELECCIÓN")) return "En elaboración";
        return "En ejecución";
    }

    private static string ToTitleCaseShort(string raw)
    {
        var clean = raw.Trim();
        if (clean.Length == 0) return clean;
        return CultureInfo.GetCultureInfo("es-PE").TextInfo.ToTitleCase(clean.ToLowerInvariant());
    }

    private static string? ReadString(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val)) return null;
        return val.ValueKind switch
        {
            JsonValueKind.String => val.GetString()?.Trim(),
            JsonValueKind.Number => val.GetRawText(),
            _ => null
        };
    }

    private static double ReadDouble(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val)) return 0d;
        if (val.ValueKind == JsonValueKind.Number && val.TryGetDouble(out var d)) return d;
        if (val.ValueKind == JsonValueKind.String && double.TryParse(val.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ds)) return ds;
        return 0d;
    }

    private static decimal ReadDecimal(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val)) return 0m;
        if (val.ValueKind == JsonValueKind.Number && val.TryGetDecimal(out var d)) return d;
        if (val.ValueKind == JsonValueKind.String && decimal.TryParse(val.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var ds)) return ds;
        return 0m;
    }

    private static long ReadLong(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val)) return 0L;
        if (val.ValueKind == JsonValueKind.Number && val.TryGetInt64(out var l)) return l;
        if (val.ValueKind == JsonValueKind.String && long.TryParse(val.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ls)) return ls;
        return 0L;
    }
}
