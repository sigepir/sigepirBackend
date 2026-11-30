using System.Text.Json.Serialization;

namespace PNSR.SGPI.Application.DTOs;

/// <summary>
/// Filtros de consulta para la capa GIS de proyectos y riesgos del PNSR.
/// Permite al desarrollador GIS filtrar desde OpenLayers/ArcGIS por Unidad Operativa,
/// Nivel de Riesgo, Departamento, Provincia, Distrito, Etapa, Estado o Priorización.
/// </summary>
public sealed record GisFilterQuery(
    string? Uo = null,
    string? NivelRiesgo = null,
    string? Severidad = null,
    string? Dep = null,
    string? Prov = null,
    string? Dist = null,
    string? Etapa = null,
    string? Estado = null,
    string? Priorizado = null,
    bool SoloConRiesgos = false,
    bool IncluirSinCoordenadas = false);

/// <summary>
/// Punto ligero compatible 1:1 con MapaProjectPoint de visor_pnsr (mapa.component.ts)
/// enriquecido con atributos financieros, de avance, alertas y metadatos ArcGIS OGEI.
/// </summary>
public sealed record GisProyectoRiesgoPointDto(
    string Cui,
    string? CodigoSnip,
    string? IdProyectoSsp,
    string Corto,
    string Nombre,
    string Uo,
    string UoLabel,
    string Etapa,
    string Modalidad,
    string Estado,
    string? SubEstadoArcGis,
    string? Ubigeo,
    string? UbigeoCentroPoblado,
    string? CentroPoblado,
    string Dep,
    string Prov,
    string Dist,
    string Zona,
    double Lat,
    double Lng,
    string FuenteCoordenada,
    string? RiskLevel,
    string SeveridadSemaforo,
    string ColorHex,
    decimal MaxPuntajeRiesgo,
    int ActiveRiskCount,
    int CriticalRiskCount,
    int HighRiskCount,
    int AlertasCriticasCount,
    decimal Pia,
    decimal Pim,
    decimal Certificado,
    decimal ComprometidoAnual,
    decimal Devengado,
    decimal Girado,
    decimal EjecucionFinancieraPct,
    decimal CostoInversionActualizado,
    decimal? AvanceFisicoPct,
    decimal? AvanceProgramadoPct,
    string CulminaAnioVigente,
    string Priorizado,
    int? Beneficiarios,
    int? ConexionesAguaNuevas,
    int? ConexionesAlcantarilladoUbs,
    int? ConexionesTotales,
    string? UrlSspDashboard,
    string? UrlSspAyudaMemoriaPdf,
    DateTimeOffset? FechaActualizacionArcGis);

/// <summary>
/// Resumen estadístico y listado de puntos para el visor GIS y dashboard cartográfico.
/// </summary>
public sealed record GisMapaResumenResponse(
    DateOnly FechaCorte,
    int TotalProyectosGeorreferenciados,
    int TotalCriticos,
    int TotalAltos,
    int TotalModerados,
    int TotalBajos,
    int TotalSinRiesgo,
    IReadOnlyList<GisProyectoRiesgoPointDto> Puntos);

/// <summary>
/// GeoJSON RFC 7946 FeatureCollection listo para cargar directamente en OpenLayers:
/// new VectorSource({ url: '/api/v1/gis/proyectos-riesgos.geojson', format: new GeoJSON() })
/// </summary>
public sealed record GeoJsonFeatureCollectionDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("metadata")] GeoJsonMetadataDto Metadata,
    [property: JsonPropertyName("features")] IReadOnlyList<GeoJsonFeatureDto> Features);

public sealed record GeoJsonMetadataDto(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("crs")] string Crs,
    [property: JsonPropertyName("fechaCorte")] DateOnly FechaCorte,
    [property: JsonPropertyName("generatedAtUtc")] DateTimeOffset GeneratedAtUtc,
    [property: JsonPropertyName("totalFeatures")] int TotalFeatures,
    [property: JsonPropertyName("countsByRiskLevel")] IReadOnlyDictionary<string, int> CountsByRiskLevel);

public sealed record GeoJsonFeatureDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("geometry")] GeoJsonPointGeometryDto? Geometry,
    [property: JsonPropertyName("properties")] GisProyectoRiesgoPointDto Properties);

public sealed record GeoJsonPointGeometryDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("coordinates")] IReadOnlyList<double> Coordinates);

/// <summary>
/// Catálogo de servicios y capas ArcGIS REST oficiales (MVCS OGEI + MEF GeoInvierte)
/// preconfigurados para que el desarrollador GIS del visor los consuma directamente.
/// </summary>
public sealed record GisCapasCatalogoResponse(
    string ServidorArcGisMvcsBaseUrl,
    string ServidorArcGisMefBaseUrl,
    IReadOnlyList<GisCapaExternaConfigDto> CapasOficiales,
    IReadOnlyDictionary<string, string> SimbologiaSemaforoRiesgos);

public sealed record GisCapaExternaConfigDto(
    string Id,
    string Titulo,
    string Entidad,
    string ServiceUrl,
    int LayerId,
    string QueryUrlJson,
    string QueryUrlGeoJson,
    string FiltroWherePnsr,
    string CampoLlaveCui,
    string ProyeccionWkid,
    string Descripcion,
    IReadOnlyList<string> CamposPrincipales);
