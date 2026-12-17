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

    /// <summary>Cadena de conexión de solo lectura (login ro) al servidor/BD de vistas de OGEI.</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Vista SQL anual de presupuesto SIAF por CUI (UE 1443).</summary>
    public string SiafPresupuestoView { get; set; } = "dbo.vw_SIGEPIR_SIAF_Presupuesto";

    /// <summary>Vista SQL mensual (01..12) de devengado/girado SIAF por CUI.</summary>
    public string SiafDevengadoMensualView { get; set; } = "dbo.vw_SIGEPIR_SIAF_DevengadoMensual";

    /// <summary>Vista SQL de contratos, órdenes y procesos de selección SIGA por CUI.</summary>
    public string SigaContratosProcesosView { get; set; } = "dbo.vw_SIGEPIR_SIGA_ContratosProcesos";

    /// <summary>Timeout de consulta SQL en segundos.</summary>
    public int CommandTimeoutSeconds { get; set; } = 60;
}
