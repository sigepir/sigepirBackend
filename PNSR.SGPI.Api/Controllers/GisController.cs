using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Api.Controllers;

/// <summary>
/// Endpoints especializados para el desarrollador GIS / Cartografía (OpenLayers &amp; ArcGIS REST).
/// Provee puntos de proyectos con semáforo de riesgos (CRÍTICO, ALTA, MODERADA, BAJA),
/// FeatureCollection en formato GeoJSON RFC 7946, consulta de coordenadas por CUI y
/// puente directo hacia las capas oficiales de OGEI-MVCS (portalgis.vivienda.gob.pe).
/// </summary>
[ApiController]
[Route("api/v1/gis")]
[AllowAnonymous]
public sealed class GisController(IGisService gisService) : ControllerBase
{
    /// <summary>
    /// Devuelve el catálogo de capas ArcGIS REST oficiales (OGEI-MVCS y GeoInvierte-MEF)
    /// y la paleta oficial de colores del semáforo de riesgos para configurar el visor OpenLayers.
    /// </summary>
    [HttpGet("capas-oficiales")]
    [ProducesResponseType(typeof(GisCapasCatalogoResponse), StatusCodes.Status200OK)]
    public ActionResult<GisCapasCatalogoResponse> GetCapasOficiales()
        => Ok(gisService.GetCatalogoCapasOficiales());

    /// <summary>
    /// Devuelve los puntos georreferenciados de los proyectos gestionados y su resumen de riesgos
    /// (compatible 1:1 con MapaProjectPoint[] del componente mapa.component.ts del frontend).
    /// Permite filtrar por uo, nivelRiesgo (CRÍTICO, ALTA, MODERADA, BAJA, altos, crit),
    /// severidad (CRITICO_ROJO, ALTO_ROJO, MEDIO_AMARILLO, BAJO_VERDE), dep, prov, dist, etapa, estado y priorizado.
    /// </summary>
    [HttpGet("proyectos-riesgos")]
    [ProducesResponseType(typeof(GisMapaResumenResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<GisMapaResumenResponse>> GetProyectosRiesgos(
        [FromQuery] GisFilterQuery filter,
        CancellationToken ct)
        => Ok(await gisService.GetProyectosRiesgosPuntosAsync(filter, ct));

    /// <summary>
    /// Devuelve un GeoJSON FeatureCollection (RFC 7946, EPSG:4326) listo para consumirse
    /// directamente en OpenLayers mediante VectorSource + GeoJSON format.
    /// Cada Feature tiene geometry Point [lng, lat] y en properties el semáforo de riesgo,
    /// presupuesto SIAF (PIA, PIM, Certificado, Comprometido, Devengado, Girado) y avance físico.
    /// </summary>
    [HttpGet("proyectos-riesgos.geojson")]
    [Produces("application/geo+json", "application/json")]
    [ProducesResponseType(typeof(GeoJsonFeatureCollectionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProyectosRiesgosGeoJson(
        [FromQuery] GisFilterQuery filter,
        CancellationToken ct)
    {
        var geoJson = await gisService.GetProyectosRiesgosGeoJsonAsync(filter, ct);
        return new JsonResult(geoJson)
        {
            ContentType = "application/geo+json; charset=utf-8",
            StatusCode = StatusCodes.Status200OK
        };
    }

    /// <summary>
    /// Obtiene la georreferenciación oficial (Latitud/Longitud WGS84), Ubigeo, Centro Poblado,
    /// presupuesto SIAF 2026 y nivel de riesgo para un CUI específico (ej. 2303142),
    /// consultando la BD local + OGEI-MVCS (Mapa_Inversiones_MEF y Mapa_Proyectos_PIP_MVCS) + GeoInvierte MEF.
    /// </summary>
    [HttpGet("proyectos/{cui}")]
    [ProducesResponseType(typeof(GisProyectoRiesgoPointDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GisProyectoRiesgoPointDto>> GetProyectoGisByCui(
        [FromRoute] string cui,
        [FromQuery] bool refresh = false,
        CancellationToken ct = default)
    {
        var point = await gisService.GetProyectoGeorreferenciaByCuiAsync(cui, refresh, ct);
        if (point is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Proyecto no encontrado en capas GIS",
                Detail = $"No se encontraron coordenadas ni datos para el CUI '{cui}' en la BD local ni en los servicios ArcGIS de OGEI-MVCS / GeoInvierte.",
                Status = StatusCodes.Status404NotFound
            });
        }
        return Ok(point);
    }

    /// <summary>
    /// Consulta en bloque la cartera activa del PNSR (~388 proyectos) directamente desde
    /// el servidor ArcGIS REST de OGEI-MVCS (Mapa_Inversiones_MEF + Mapa_Proyectos_PIP_MVCS)
    /// y la cruza en memoria con los riesgos registrados en el sistema.
    /// </summary>
    [HttpGet("arcgis-mvcs/cartera-pnsr")]
    [ProducesResponseType(typeof(IReadOnlyList<GisProyectoRiesgoPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GisProyectoRiesgoPointDto>>> GetCarteraArcGisMvcs(
        [FromQuery] GisFilterQuery filter,
        [FromQuery] int maxRecords = 500,
        [FromQuery] bool forceRefresh = false,
        CancellationToken ct = default)
    {
        var items = await gisService.FetchCarteraArcGisMvcsAsync(maxRecords, forceRefresh, ct);

        if (!string.IsNullOrWhiteSpace(filter.Dep))
            items = items.Where(x => x.Dep.Equals(filter.Dep.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Prov))
            items = items.Where(x => x.Prov.Equals(filter.Prov.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Dist))
            items = items.Where(x => x.Dist.Equals(filter.Dist.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Uo))
            items = items.Where(x => x.Uo.Equals(filter.Uo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.NivelRiesgo))
            items = items.Where(x => string.Equals(x.RiskLevel, filter.NivelRiesgo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        return Ok(items);
    }

    /// <summary>
    /// Devuelve toda la cartera activa de OGEI-MVCS (~388 proyectos reales del PNSR) en formato GeoJSON RFC 7946
    /// cruzada con el semáforo de riesgos del SGPI, lista para cargarse como VectorSource en OpenLayers.
    /// </summary>
    [HttpGet("arcgis-mvcs/cartera-pnsr.geojson")]
    [Produces("application/geo+json", "application/json")]
    [ProducesResponseType(typeof(GeoJsonFeatureCollectionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCarteraArcGisMvcsGeoJson(
        [FromQuery] GisFilterQuery filter,
        [FromQuery] int maxRecords = 500,
        [FromQuery] bool forceRefresh = false,
        CancellationToken ct = default)
    {
        var items = await gisService.FetchCarteraArcGisMvcsAsync(maxRecords, forceRefresh, ct);

        if (!string.IsNullOrWhiteSpace(filter.Dep))
            items = items.Where(x => x.Dep.Equals(filter.Dep.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Prov))
            items = items.Where(x => x.Prov.Equals(filter.Prov.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Dist))
            items = items.Where(x => x.Dist.Equals(filter.Dist.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(filter.Uo))
            items = items.Where(x => x.Uo.Equals(filter.Uo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        var features = items
            .Where(pt => filter.IncluirSinCoordenadas || (pt.Lat != 0 && pt.Lng != 0))
            .Select(pt => new GeoJsonFeatureDto(
                Type: "Feature",
                Id: pt.Cui,
                Geometry: (pt.Lat != 0 && pt.Lng != 0) ? new GeoJsonPointGeometryDto("Point", [pt.Lng, pt.Lat]) : null,
                Properties: pt))
            .ToList();

        var counts = new Dictionary<string, int>
        {
            ["CRÍTICO"] = features.Count(f => f.Properties.RiskLevel == "CRÍTICO"),
            ["ALTA"] = features.Count(f => f.Properties.RiskLevel == "ALTA"),
            ["MODERADA"] = features.Count(f => f.Properties.RiskLevel == "MODERADA"),
            ["BAJA"] = features.Count(f => f.Properties.RiskLevel == "BAJA"),
            ["SIN_RIESGO"] = features.Count(f => string.IsNullOrEmpty(f.Properties.RiskLevel))
        };

        var collection = new GeoJsonFeatureCollectionDto(
            Type: "FeatureCollection",
            Metadata: new GeoJsonMetadataDto(
                Title: "PNSR — Cartera Activa OGEI-MVCS + Semáforo de Riesgos SGPI (EPSG:4326)",
                Crs: "EPSG:4326",
                FechaCorte: DateOnly.FromDateTime(DateTime.UtcNow),
                GeneratedAtUtc: DateTimeOffset.UtcNow,
                TotalFeatures: features.Count,
                CountsByRiskLevel: counts),
            Features: features);

        return new JsonResult(collection)
        {
            ContentType = "application/geo+json; charset=utf-8",
            StatusCode = StatusCodes.Status200OK
        };
    }
}
