namespace PNSR.SGPI.Infrastructure.Configuration;

/// <summary>
/// Configuración tipada para envío de correos electrónicos institucionales (sección "EmailSettings").
/// Soporta modos:
/// - "SMTP": envío real mediante servidor SMTP institucional (Exchange/Office365/Zimbra/Relay MVCS).
/// - "FILE_PREVIEW": guarda el archivo .html renderizado en disco para inspección visual (ideal en Dev/QA).
/// - "LOG_ONLY": registra el intento en logs sin enviar ni escribir archivos.
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "EmailSettings";

    public bool Enabled { get; set; } = true;

    /// <summary>Modo de transporte: SMTP | FILE_PREVIEW | LOG_ONLY.</summary>
    public string Provider { get; set; } = "SMTP";

    /// <summary>Si es true, el job periódico despacha notificaciones tras recalcular alertas.</summary>
    public bool AutoDispatchOnAlertCycle { get; set; } = false;

    public string SmtpHost { get; set; } = "smtp.office365.com";
    public int SmtpPort { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public string FromAddress { get; set; } = "notificaciones.sigepir@vivienda.gob.pe";
    public string FromDisplayName { get; set; } = "SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos (PNSR · MVCS)";
    public string? ReplyToAddress { get; set; } = "soporte.pnsr@vivienda.gob.pe";

    /// <summary>URL base del frontend para enlaces profundos (/seguimiento/cartera?cui=... y /seguimiento/alertas).</summary>
    public string FrontendBaseUrl { get; set; } = "http://localhost:4200";

    /// <summary>URL pública opcional del logotipo MVCS/PNSR. Si está vacía, se renderiza la insignia tipográfica institucional MVCS.</summary>
    public string? LogoUrl { get; set; }

    /// <summary>Carpeta donde se guardan los correos .html en modo FILE_PREVIEW.</summary>
    public string PreviewOutputDirectory { get; set; } = "App_Data/email-previews";

    /// <summary>Severidad mínima para envío inmediato por correo: Crítica | Alta | Media.</summary>
    public string MinSeverityForImmediateEmail { get; set; } = "Crítica";

    /// <summary>Cantidad máxima de alertas listadas en un correo resumen (digest).</summary>
    public int MaxAlertsPerDigestEmail { get; set; } = 25;

    /// <summary>Tiempo máximo de espera SMTP en segundos.</summary>
    public int TimeoutSeconds { get; set; } = 30;
}
