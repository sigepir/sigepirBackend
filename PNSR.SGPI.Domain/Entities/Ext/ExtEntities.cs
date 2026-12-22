using PNSR.SGPI.Domain.Common;

namespace PNSR.SGPI.Domain.Entities.Ext;

public sealed class Fuente : SoftDeletableEntity
{
    public long FuenteId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string EntidadEmisora { get; set; } = string.Empty;
    public long MecanismoFuenteId { get; set; }
    public string? UrlReferencia { get; set; }
    public short PrioridadGeneral { get; set; } = 10;

    public Cfg.MecanismoFuente? MecanismoFuente { get; set; }
}

public sealed class SecretoReferencia : SoftDeletableEntity
{
    public long SecretoReferenciaId { get; set; }
    public long FuenteId { get; set; }
    public string ClaveLogica { get; set; } = string.Empty;
    public string ProveedorVault { get; set; } = string.Empty;
    public string RutaSecreto { get; set; } = string.Empty;
    public DateTimeOffset? FechaRotacion { get; set; }

    public Fuente? Fuente { get; set; }
}

public sealed class MapeoCampo : SoftDeletableEntity
{
    public long MapeoCampoId { get; set; }
    public long FuenteId { get; set; }
    public string CampoOrigen { get; set; } = string.Empty;
    public string TablaDestino { get; set; } = string.Empty;
    public string ColumnaDestino { get; set; } = string.Empty;
    public string? Transformacion { get; set; }
    public bool EsObligatorio { get; set; }

    public Fuente? Fuente { get; set; }
}

public sealed class TrabajoSincronizacion : SoftDeletableEntity
{
    public long TrabajoSincronizacionId { get; set; }
    public long FuenteId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string ExpresionCron { get; set; } = string.Empty;
    public short ReintentosMax { get; set; } = 3;
    public int TimeoutSegundos { get; set; } = 120;
    public bool Habilitado { get; set; } = true;

    public Fuente? Fuente { get; set; }
}

public sealed class LoteCarga : AuditableEntity
{
    public long LoteCargaId { get; set; }
    public long FuenteId { get; set; }
    public long? TrabajoSincronizacionId { get; set; }
    public string TipoEjecucion { get; set; } = "MANUAL";
    public DateOnly FechaCorte { get; set; }
    public DateTimeOffset FechaInicio { get; set; }
    public DateTimeOffset? FechaFin { get; set; }
    public long EstadoLoteId { get; set; }
    public int RegistrosLeidos { get; set; }
    public int RegistrosAplicados { get; set; }
    public int RegistrosError { get; set; }
    public string? HashArchivo { get; set; }
    public long? UsuarioId { get; set; }
    public string? Detalle { get; set; }

    public Fuente? Fuente { get; set; }
    public TrabajoSincronizacion? TrabajoSincronizacion { get; set; }
    public Cfg.EstadoLote? EstadoLote { get; set; }
    public Sec.Usuario? Usuario { get; set; }
    public ICollection<ErrorCarga> Errores { get; set; } = new List<ErrorCarga>();
}

public sealed class ErrorCarga : AuditableEntity
{
    public long ErrorCargaId { get; set; }
    public long LoteCargaId { get; set; }
    public string? ClaveRegistro { get; set; }
    public string CodigoError { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string? CargaUtilJson { get; set; }

    public LoteCarga? LoteCarga { get; set; }
}

/// <summary>
/// Caché de solo lectura sincronizado desde SSP por CUI (Principio Cero Duplicación).
/// </summary>
public sealed class CacheSspProyecto : AuditableEntity
{
    public string Cui { get; set; } = string.Empty;
    public string NombreOficial { get; set; } = string.Empty;
    public string UnidadSspCodigo { get; set; } = string.Empty;
    public long EtapaProyectoId { get; set; }
    public long ModalidadEjecucionId { get; set; }
    public long EstadoProyectoId { get; set; }
    public long? UbigeoId { get; set; }
    public int? Beneficiarios { get; set; }
    public int? Conexiones { get; set; }
    public decimal CostoInversion { get; set; }
    public decimal DeficitEstimado { get; set; }
    public decimal? AvanceFisicoReal { get; set; }
    public decimal? AvanceFisicoProg { get; set; }
    public decimal? RitmoSemanal { get; set; }
    public DateOnly? FechaTerminoVigente { get; set; }
    public string? ContratoJson { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public long FuenteId { get; set; }
    public DateOnly FechaCorte { get; set; }
    public long LoteCargaId { get; set; }
    public string HashRegistro { get; set; } = string.Empty;

    public Cfg.EtapaProyecto? EtapaProyecto { get; set; }
    public Cfg.ModalidadEjecucion? ModalidadEjecucion { get; set; }
    public Cfg.EstadoProyecto? EstadoProyecto { get; set; }
    public Cfg.Ubigeo? Ubigeo { get; set; }
    public Fuente? Fuente { get; set; }
    public LoteCarga? LoteCarga { get; set; }
}

public sealed class CacheMefPresupuesto : AuditableEntity
{
    public long CacheMefPresupuestoId { get; set; }
    public string Cui { get; set; } = string.Empty;
    public short Anio { get; set; }
    public short Mes { get; set; }
    public decimal Pia { get; set; }
    public decimal Pim { get; set; }
    public decimal Certificado { get; set; }
    public decimal Comprometido { get; set; }
    public decimal Devengado { get; set; }
    public decimal Girado { get; set; }
    public string? EstadoSsi { get; set; }
    public long FuenteId { get; set; }
    public DateOnly FechaCorte { get; set; }
    public long LoteCargaId { get; set; }
    public string HashRegistro { get; set; } = string.Empty;

    public Fuente? Fuente { get; set; }
    public LoteCarga? LoteCarga { get; set; }
}

public sealed class CacheCurvaSOficial : AuditableEntity
{
    public long CacheCurvaSOficialId { get; set; }
    public string Cui { get; set; } = string.Empty;
    public DateOnly FechaPunto { get; set; }
    public decimal ProgramadoPct { get; set; }
    public decimal FisicoPct { get; set; }
    public decimal FinancieroPct { get; set; }
    public long FuenteId { get; set; }
    public DateOnly FechaCorte { get; set; }
    public long LoteCargaId { get; set; }
    public string HashRegistro { get; set; } = string.Empty;

    public Fuente? Fuente { get; set; }
    public LoteCarga? LoteCarga { get; set; }
}

public sealed class StagingCarga : AuditableEntity
{
    public long StagingCargaId { get; set; }
    public long LoteCargaId { get; set; }
    public long FuenteId { get; set; }
    public string? Cui { get; set; }
    public string? ClaveExterna { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public string HashRegistro { get; set; } = string.Empty;
    public bool Procesado { get; set; }

    public LoteCarga? LoteCarga { get; set; }
    public Fuente? Fuente { get; set; }
}

/// <summary>
/// Caché L2 persistente en SQL Server para el snapshot crudo comprimido (GZip)
/// de la API de monitoreo SSP-MVCS por sección (tipo 1..10).
/// </summary>
public sealed class CacheSspMonitoreoRaw : AuditableEntity
{
    public byte TipoSeccion { get; set; }
    public byte[] PayloadGzip { get; set; } = [];
    public int TotalRegistros { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public DateTimeOffset FechaActualizacionUtc { get; set; }
}
