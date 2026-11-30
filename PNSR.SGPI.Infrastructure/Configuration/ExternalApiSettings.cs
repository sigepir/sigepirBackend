// ============================================================================
// Archivo: ExternalApiSettings.cs
// Capa:    PNSR.SGPI.Infrastructure - Configuración
// Descripción: Records de configuración que mapean las secciones del
//              appsettings.json para JWT y APIs externas.
// ============================================================================

namespace PNSR.SGPI.Infrastructure.Configuration;

/// <summary>
/// Record que mapea la sección "JwtSettings" del archivo de configuración.
/// Contiene los parámetros necesarios para la generación y validación de tokens JWT.
/// </summary>
public record JwtSettings
{
    /// <summary>Clave secreta para firmar los tokens.</summary>
    public required string SecretKey { get; init; }

    /// <summary>Emisor del token (iss claim).</summary>
    public required string Issuer { get; init; }

    /// <summary>Audiencia del token (aud claim).</summary>
    public required string Audience { get; init; }

    /// <summary>Tiempo de expiración del token en minutos.</summary>
    public int ExpirationInMinutes { get; init; } = 120;
}

/// <summary>
/// Record que mapea la sección "ExternalApis" del archivo de configuración.
/// Contiene las URLs base de los servicios externos gubernamentales.
/// </summary>
public record ExternalApiSettings
{
    /// <summary>URL base del API de SEACE (contrataciones del Estado).</summary>
    public required string SeaceUrl { get; init; }

    /// <summary>URL base del API de SSI del MEF (seguimiento de inversiones).</summary>
    public required string SsiMefUrl { get; init; }

    /// <summary>URL base del API de SSP del MVCS (seguimiento de proyectos).</summary>
    public required string SspMvcsUrl { get; init; }

    /// <summary>Proveedor activo de cartera SSP: OGEI_ARCGIS o HTTP_SSP.</summary>
    public string SspProvider { get; init; } = "OGEI_ARCGIS";

    /// <summary>URL base de Datos Abiertos MEF (CKAN).</summary>
    public string MefDatosAbiertosUrl { get; init; } = "https://api.datosabiertos.mef.gob.pe/";

    /// <summary>URL base del servicio web SSI / Invierte.pe del MEF.</summary>
    public string InvierteWsUrl { get; init; } = "https://ofi5.mef.gob.pe/invierteWS/";
}
