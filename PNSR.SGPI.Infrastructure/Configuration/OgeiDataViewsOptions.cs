namespace PNSR.SGPI.Infrastructure.Configuration;

/// <summary>
/// Configuración tipada para lectura de vistas SQL de solo lectura en OGEI-MVCS (SIAF y SIGA).
/// Permite activar la integración en Producción/QAS únicamente cambiando Enabled=true y ConnectionString,
/// sin modificar código ni esquemas de BD_SIGEPIR.
/// </summary>
public sealed class OgeiDataViewsOptions
{
    public const string SectionName = "OgeiDataViews";

    /// <summary>Habilita la consulta a las vistas SQL de solo lectura en OGEI (SIAF/SIGA).</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>Cadena de conexión de solo lectura (login ro) al servidor/BD de vistas SIAF (o BD unificada SIAF+SIGA).</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Cadena de conexión opcional de solo lectura para la BD de SIGA cuando SIGA reside en un servidor o BD
    /// separado de SIAF. Si se deja vacía, se reutiliza <see cref="ConnectionString"/>.
    /// </summary>
    public string SigaConnectionString { get; set; } = string.Empty;

    public string EffectiveSigaConnectionString =>
        !string.IsNullOrWhiteSpace(SigaConnectionString) ? SigaConnectionString : ConnectionString;

    /// <summary>Vista SQL anual de presupuesto SIAF por CUI (UE 1443).</summary>
    public string SiafPresupuestoView { get; set; } = "dbo.vw_SIGEPIR_SIAF_Presupuesto";

    /// <summary>Vista SQL mensual (01..12) de devengado/girado SIAF por CUI.</summary>
    public string SiafDevengadoMensualView { get; set; } = "dbo.vw_SIGEPIR_SIAF_DevengadoMensual";

    /// <summary>Vista SQL de contratos, órdenes y procesos de selección SIGA por CUI.</summary>
    public string SigaContratosProcesosView { get; set; } = "dbo.vw_SIGEPIR_SIGA_ContratosProcesos";

    /// <summary>Timeout de consulta SQL en segundos.</summary>
    public int CommandTimeoutSeconds { get; set; } = 60;

    /// <summary>
    /// Configuración opcional para lectura directa (solo lectura, sin bloqueos) de archivos Visual FoxPro (.DBF)
    /// del SIAF-SP en carpeta compartida SMB (ej. \\192.168.74.170\siaf_sp$\SIAF_VFP\DATA).
    /// Cuando está habilitada, tiene prioridad sobre ConnectionString para la lectura de SIAF.
    /// </summary>
    public SiafDbfOptions SiafDbf { get; set; } = new();
}

public sealed class SiafDbfOptions
{
    /// <summary>Habilita la lectura nativa de los 3 DBF de SIAF (meta.DBF, gasto.DBF, gasto_acumulado.dbf).</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>Ruta local o UNC a la carpeta DATA del SIAF (ej. \\192.168.74.170\siaf_sp$\SIAF_VFP\DATA).</summary>
    public string FolderPath { get; set; } = string.Empty;

    /// <summary>
    /// Raíz del recurso compartido SMB para autenticación (opcional; si se omite se deduce de \\servidor\recurso).
    /// </summary>
    public string ShareRoot { get; set; } = string.Empty;

    /// <summary>Dominio Windows opcional para autenticación SMB (ej. PNSR).</summary>
    public string Domain { get; set; } = string.Empty;

    /// <summary>Usuario de solo lectura para la carpeta SIAF (ej. u_sigepir_ogei_ro). Si se omite, usa la identidad del proceso/AppPool.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Contraseña de solo lectura para autenticación SMB (inyectar vía variable de entorno en QAS/PROD).</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Código de Unidad Ejecutora a filtrar (por defecto 001443 / 1443 — PNSR).</summary>
    public string SecEjec { get; set; } = "001443";

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(FolderPath);
}
