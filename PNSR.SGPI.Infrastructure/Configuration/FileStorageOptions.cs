namespace PNSR.SGPI.Infrastructure.Configuration;

/// <summary>
/// Configuración tipada para almacenamiento de archivos y evidencias de Seguimiento (sección "FileStorage").
/// Soporta GOOGLE_DRIVE (producción, vía API Drive v3 con Cuenta de Servicio) y LOCAL_DEV (desarrollo local).
/// </summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>Proveedor activo: GOOGLE_DRIVE | LOCAL_DEV.</summary>
    public string Provider { get; set; } = "LOCAL_DEV";

    /// <summary>Carpeta raíz en disco para modo LOCAL_DEV (opcional).</summary>
    public string? LocalRootPath { get; set; }

    public GoogleDriveOptions GoogleDrive { get; set; } = new();
}

public sealed class GoogleDriveOptions
{
    /// <summary>Ruta local/servidor al archivo JSON de Cuenta de Servicio de Google Cloud.</summary>
    public string? ServiceAccountJsonPath { get; set; }

    /// <summary>Alternativa al archivo en disco: JSON de Cuenta de Servicio codificado en Base64 (ideal para env vars / Secret Manager).</summary>
    public string? ServiceAccountJsonBase64 { get; set; }

    /// <summary>ID de la carpeta raíz de Google Drive compartida con el correo client_email de la Cuenta de Servicio.</summary>
    public string? RootFolderId { get; set; }

    /// <summary>Opcional. ID de la Unidad Compartida (Shared Drive) de Google Workspace.</summary>
    public string? SharedDriveId { get; set; }

    /// <summary>Prefijo de subcarpetas dentro de RootFolderId (por defecto "SIGEPIR/Seguimiento").</summary>
    public string FolderPrefix { get; set; } = "SIGEPIR/Seguimiento";

    /// <summary>Timeout HTTP en segundos para subidas y descargas contra Google Drive API v3.</summary>
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Opcional (entornos DEV con Mi Unidad personal). Client ID de OAuth 2.0.</summary>
    public string? OAuthClientId { get; set; }

    /// <summary>Opcional (entornos DEV con Mi Unidad personal). Client Secret de OAuth 2.0.</summary>
    public string? OAuthClientSecret { get; set; }

    /// <summary>Opcional (entornos DEV con Mi Unidad personal). Refresh Token de OAuth 2.0.</summary>
    public string? OAuthRefreshToken { get; set; }
}
