namespace PNSR.SGPI.Infrastructure.Configuration;

/// <summary>
/// Opciones tipadas para la API oficial de Información del SSP-MVCS
/// (sección "SspApi" en appsettings.json).
/// </summary>
public sealed class SspOptions
{
    public const string SectionName = "SspApi";

    /// <summary>URL base de la API SSP (p. ej. https://monitoreo.vivienda.gob.pe/api/v1).</summary>
    public string BaseUrl { get; set; } = "https://monitoreo.vivienda.gob.pe/api/v1";

    /// <summary>Usuario institucional asignado por OTI-MVCS para POST /auth/login.</summary>
    public string Usuario { get; set; } = string.Empty;

    /// <summary>Clave institucional (inyectar mediante User Secrets, variables de entorno o Secrets Manager).</summary>
    public string Clave { get; set; } = string.Empty;

    /// <summary>Tamaño de página por defecto (la API pagina por cantidad de proyectos, no por filas).</summary>
    public int DefaultPageSize { get; set; } = 200;

    /// <summary>Tiempo máximo por solicitud HTTP en segundos.</summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Cantidad máxima de reintentos ante fallos transitorios (5xx, 429 o error de red).</summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>Margen de seguridad en segundos antes de expiresAt para renovar el JWT preventivamente (mín. 5 min según doc. SSP).</summary>
    public int TokenSafetyMarginSeconds { get; set; } = 300;

    /// <summary>Límite de páginas por sincronización (configurable según el tamaño de cartera a sincronizar).</summary>
    public int MaxPagesGuard { get; set; } = 10;

    /// <summary>Intervalo en minutos para refrescar en segundo plano el snapshot nacional SSP (tipo=1) del geovisor.</summary>
    public int MonitoreoRefreshMinutes { get; set; } = 10;
}
