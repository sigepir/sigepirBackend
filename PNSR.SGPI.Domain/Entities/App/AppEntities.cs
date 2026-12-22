using PNSR.SGPI.Domain.Common;

namespace PNSR.SGPI.Domain.Entities.App;

public sealed class Archivo : SoftDeletableEntity
{
    public long ArchivoId { get; set; }
    public string Proveedor { get; set; } = "GOOGLE_DRIVE";
    public string DriveFileId { get; set; } = string.Empty;
    public string? DriveRuta { get; set; }
    public string NombreOriginal { get; set; } = string.Empty;
    public string TipoMime { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public string EntidadTipo { get; set; } = string.Empty;
    public long EntidadId { get; set; }
    public long TipoEvidenciaId { get; set; }
    public string EstadoEscaneo { get; set; } = "PENDIENTE";
    public string EstadoVerificacion { get; set; } = "OK";
    public DateTimeOffset? FechaVerificacion { get; set; }
    public long UsuarioId { get; set; }

    public Cfg.TipoEvidencia? TipoEvidencia { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class ProyectoGestion : SoftDeletableEntity
{
    public long ProyectoGestionId { get; set; }
    public string Cui { get; set; } = string.Empty;
    public string? NombreCorto { get; set; }
    public long UnidadOrganicaId { get; set; }
    public string TipoCartera { get; set; } = "DIRECTA";
    public string CulminaAnioVigente { get; set; } = "Duda";
    public bool EsMultianualSiguiente { get; set; }
    public long? UsuarioIdResponsable { get; set; }
    public long? UsuarioIdValidador { get; set; }
    public string? SubunidadCodigo { get; set; }
    public long FuenteIdPrimaria { get; set; }
    public bool EsSaldoObra { get; set; }
    public bool EsCarteraPriorizadaMvcs { get; set; }

    public Ext.CacheSspProyecto? CacheSsp { get; set; }
    public Sec.UnidadOrganica? UnidadOrganica { get; set; }
    public Sec.Usuario? UsuarioResponsable { get; set; }
    public Sec.Usuario? UsuarioValidador { get; set; }
    public Ext.Fuente? FuentePrimaria { get; set; }
    public Priorizacion? Priorizacion { get; set; }
    public ICollection<Hito> Hitos { get; set; } = new List<Hito>();
    public ICollection<SeguimientoSemanal> Seguimientos { get; set; } = new List<SeguimientoSemanal>();
    public ICollection<Riesgo> Riesgos { get; set; } = new List<Riesgo>();
    public ICollection<Compromiso> Compromisos { get; set; } = new List<Compromiso>();
    public ICollection<ContrasteFuente> Contrastes { get; set; } = new List<ContrasteFuente>();
    public ICollection<Alerta> Alertas { get; set; } = new List<Alerta>();
}

/// <summary>
/// Entidad de solo lectura (Keyless) mapeada a [App].[vw_ProyectoConsolidado].
/// </summary>
public sealed class ProyectoConsolidadoView
{
    public long ProyectoGestionId { get; set; }
    public string Cui { get; set; } = string.Empty;
    public string NombreCorto { get; set; } = string.Empty;
    public string NombreOficial { get; set; } = string.Empty;
    public string UnidadOrganicaCodigo { get; set; } = string.Empty;
    public string UnidadOrganicaSigla { get; set; } = string.Empty;
    public string TipoCartera { get; set; } = string.Empty;
    public string EtapaProyectoCodigo { get; set; } = string.Empty;
    public string EtapaProyectoDescripcion { get; set; } = string.Empty;
    public string ModalidadEjecucionCodigo { get; set; } = string.Empty;
    public string ModalidadEjecucionDescripcion { get; set; } = string.Empty;
    public string EstadoProyectoCodigo { get; set; } = string.Empty;
    public string EstadoProyectoDescripcion { get; set; } = string.Empty;
    public string? CodigoUbigeo { get; set; }
    public string? Departamento { get; set; }
    public string? Provincia { get; set; }
    public string? Distrito { get; set; }
    public string? ZonaGeografica { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public int? Beneficiarios { get; set; }
    public int? Conexiones { get; set; }
    public decimal CostoInversion { get; set; }
    public decimal DeficitEstimado { get; set; }
    public decimal? AvanceFisicoReal { get; set; }
    public decimal? AvanceFisicoProg { get; set; }
    public decimal? RitmoSemanal { get; set; }
    public DateOnly? FechaTerminoVigente { get; set; }
    public DateOnly FechaCorteSsp { get; set; }
    public short? AnioPresupuestal { get; set; }
    public decimal? Pia { get; set; }
    public decimal? Pim { get; set; }
    public decimal? Certificado { get; set; }
    public decimal? Comprometido { get; set; }
    public decimal? Devengado { get; set; }
    public decimal? Girado { get; set; }
    public string? EstadoSsi { get; set; }
    public string CulminaAnioVigente { get; set; } = string.Empty;
    public bool EsMultianualSiguiente { get; set; }
    public bool EsSaldoObra { get; set; }
    public bool EsCarteraPriorizadaMvcs { get; set; }
    public long? UsuarioIdResponsable { get; set; }
    public string? TipoPriorizacion { get; set; }
    public string? MetaPriorizadaDescripcion { get; set; }
    public DateOnly? PriorizacionFechaMeta { get; set; }
}

public sealed class ProyeccionFinanciera : SoftDeletableEntity
{
    public long ProyeccionFinancieraId { get; set; }
    public long ProyectoGestionId { get; set; }
    public short Anio { get; set; }
    public short Mes { get; set; }
    public decimal DevengadoProyectado { get; set; }
    public string? Sustento { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
}

public sealed class Hito : SoftDeletableEntity
{
    public long HitoId { get; set; }
    public long ProyectoGestionId { get; set; }
    public string CodigoHito { get; set; } = string.Empty;
    public string TipoHito { get; set; } = "T";
    public string Descripcion { get; set; } = string.Empty;
    public DateOnly FechaProgramada { get; set; }
    public DateOnly? FechaReal { get; set; }
    public string EstadoHito { get; set; } = "Pendiente";
    public bool OrigenExterno { get; set; } = true;
    public long? FuenteId { get; set; }
    public DateOnly? FechaCorte { get; set; }
    public long? LoteCargaId { get; set; }
    public string? HashRegistro { get; set; }
    public long? UsuarioRegistroId { get; set; }
    public DateTimeOffset? FechaRegistro { get; set; }
    public string EstadoValidacion { get; set; } = "VALIDADO";
    public long? UsuarioValidacionId { get; set; }
    public DateTimeOffset? FechaValidacion { get; set; }
    public string? MotivoRetiro { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Ext.Fuente? Fuente { get; set; }
    public Ext.LoteCarga? LoteCarga { get; set; }
    public ICollection<HitoReprogramacion> Reprogramaciones { get; set; } = new List<HitoReprogramacion>();
}

public sealed class HitoReprogramacion : AuditableEntity
{
    public long HitoReprogramacionId { get; set; }
    public long HitoId { get; set; }
    public DateOnly FechaAnterior { get; set; }
    public DateOnly FechaNueva { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? DocumentoSustento { get; set; }
    public long UsuarioId { get; set; }

    public Hito? Hito { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class SeguimientoSemanal : SoftDeletableEntity
{
    public long SeguimientoSemanalId { get; set; }
    public long ProyectoGestionId { get; set; }
    public DateOnly FechaCorte { get; set; }
    public decimal? AvanceFisico { get; set; }
    public string DetalleSituacional { get; set; } = string.Empty;
    public bool RevisoRiesgos { get; set; }
    public long? ArchivoId { get; set; }
    public long UsuarioId { get; set; }
    public string? EstadoValidacion { get; set; }
    public long? UsuarioIdValidador { get; set; }
    public DateTimeOffset? FechaValidacion { get; set; }
    public string? ObservacionValidacion { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Archivo? Archivo { get; set; }
    public Sec.Usuario? Usuario { get; set; }
    public Sec.Usuario? UsuarioValidador { get; set; }
    public ICollection<SeguimientoHito> SeguimientoHitos { get; set; } = new List<SeguimientoHito>();
}

public sealed class SeguimientoHito : AuditableEntity, ILogicalDeletable
{
    public long SeguimientoHitoId { get; set; }
    public long SeguimientoSemanalId { get; set; }
    public long HitoId { get; set; }
    public bool MarcadoCumplido { get; set; } = true;
    public bool Eliminado { get; set; }
    public long? UsuarioEliminacion { get; set; }
    public DateTimeOffset? FechaEliminacion { get; set; }

    public SeguimientoSemanal? SeguimientoSemanal { get; set; }
    public Hito? Hito { get; set; }
}

public sealed class RevisionRiesgo : AuditableEntity
{
    public long RevisionRiesgoId { get; set; }
    public long ProyectoGestionId { get; set; }
    public DateOnly FechaRevision { get; set; }
    public bool SinCambios { get; set; } = true;
    public long UsuarioId { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class Priorizacion : SoftDeletableEntity
{
    public long PriorizacionId { get; set; }
    public long ProyectoGestionId { get; set; }
    public string TipoPriorizacion { get; set; } = "Priorizado";
    public long MetaPriorizadaId { get; set; }
    public DateOnly FechaMeta { get; set; }
    public string Sustento { get; set; } = string.Empty;
    public long? ArchivoId { get; set; }
    public DateOnly FechaInicioVigencia { get; set; }
    public long UsuarioId { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Cfg.MetaPriorizada? MetaPriorizada { get; set; }
    public Archivo? Archivo { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class PriorizacionHistorial : AuditableEntity
{
    public long PriorizacionHistorialId { get; set; }
    public long ProyectoGestionId { get; set; }
    public DateOnly FechaEvento { get; set; }
    public long AccionPriorizacionId { get; set; }
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public long? ArchivoId { get; set; }
    public long UsuarioId { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Cfg.AccionPriorizacion? AccionPriorizacion { get; set; }
    public Archivo? Archivo { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class ContrasteFuente : SoftDeletableEntity
{
    public long ContrasteFuenteId { get; set; }
    public long ProyectoGestionId { get; set; }
    public string MetricaCodigo { get; set; } = "AVANCE_FISICO";
    public DateOnly FechaCorte { get; set; }
    public long FuenteIdPrimaria { get; set; }
    public decimal ValorPrimario { get; set; }
    public long FuenteIdSecundaria { get; set; }
    public decimal ValorSecundario { get; set; }
    public decimal DiferenciaAbs { get; private set; }
    public decimal UmbralAplicado { get; set; }
    public bool SuperaUmbral { get; private set; }
    public long EstadoConciliacionId { get; set; }
    public string? ComentarioConciliacion { get; set; }
    public long? UsuarioIdConciliador { get; set; }
    public DateTimeOffset? FechaConciliacion { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Ext.Fuente? FuentePrimaria { get; set; }
    public Ext.Fuente? FuenteSecundaria { get; set; }
    public Cfg.EstadoConciliacion? EstadoConciliacion { get; set; }
    public Sec.Usuario? UsuarioConciliador { get; set; }
}

public sealed class Riesgo : SoftDeletableEntity
{
    public long RiesgoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public long ProyectoGestionId { get; set; }
    public long? HitoId { get; set; }
    public long ComponenteObraId { get; set; }
    public long OrigenRiesgoId { get; set; }
    public bool Mitigable { get; set; } = true;
    public string Causa { get; set; } = string.Empty;
    public string Evento { get; set; } = string.Empty;
    public string Consecuencia { get; set; } = string.Empty;
    public long EscalaProbabilidadId { get; set; }
    public long EscalaImpactoId { get; set; }
    public decimal PuntajeCalculado { get; set; }
    public long UmbralRiesgoId { get; set; }
    public long NivelRiesgoId { get; set; }
    public long EstadoRiesgoId { get; set; }
    public long? EstrategiaRiesgoId { get; set; }
    public string? ResponsableTexto { get; set; }
    public DateOnly? FechaLimite { get; set; }
    public string? EstadoValidacion { get; set; }
    public long? UsuarioIdValidador { get; set; }
    public DateOnly? FechaValidacion { get; set; }
    public string? ObservacionValidacion { get; set; }
    public long? UsuarioIdRechazo { get; set; }
    public DateOnly? FechaRechazo { get; set; }
    public string? MotivoRechazo { get; set; }
    public DateOnly FechaRegistro { get; set; }
    public long UsuarioIdRegistrador { get; set; }
    public long? UsuarioIdActualizador { get; set; }
    public DateOnly? FechaActualizacion { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Hito? Hito { get; set; }
    public Cfg.ComponenteObra? ComponenteObra { get; set; }
    public Cfg.OrigenRiesgo? OrigenRiesgo { get; set; }
    public Cfg.EscalaProbabilidad? EscalaProbabilidad { get; set; }
    public Cfg.EscalaImpacto? EscalaImpacto { get; set; }
    public Cfg.UmbralRiesgo? UmbralRiesgo { get; set; }
    public Cfg.NivelRiesgo? NivelRiesgo { get; set; }
    public Cfg.EstadoRiesgo? EstadoRiesgo { get; set; }
    public Cfg.EstrategiaRiesgo? EstrategiaRiesgo { get; set; }
    public Sec.Usuario? UsuarioValidador { get; set; }
    public Sec.Usuario? UsuarioRechazo { get; set; }
    public Sec.Usuario? UsuarioRegistrador { get; set; }
    public Sec.Usuario? UsuarioActualizador { get; set; }
    public ICollection<RiesgoCategoria> Categorias { get; set; } = new List<RiesgoCategoria>();
    public ICollection<RiesgoHistorial> Historiales { get; set; } = new List<RiesgoHistorial>();
    public ICollection<PlanAccion> PlanAcciones { get; set; } = new List<PlanAccion>();
}

public sealed class RiesgoCategoria : AuditableEntity, ILogicalDeletable
{
    public long RiesgoId { get; set; }
    public long CategoriaRiesgoId { get; set; }
    public bool Eliminado { get; set; }
    public long? UsuarioEliminacion { get; set; }
    public DateTimeOffset? FechaEliminacion { get; set; }

    public Riesgo? Riesgo { get; set; }
    public Cfg.CategoriaRiesgo? CategoriaRiesgo { get; set; }
}

public sealed class RiesgoHistorial : AuditableEntity
{
    public long RiesgoHistorialId { get; set; }
    public long RiesgoId { get; set; }
    public DateOnly FechaEvento { get; set; }
    public long EscalaProbabilidadId { get; set; }
    public long EscalaImpactoId { get; set; }
    public decimal Puntaje { get; set; }
    public long? UmbralRiesgoId { get; set; }
    public string Nota { get; set; } = string.Empty;
    public long UsuarioId { get; set; }

    public Riesgo? Riesgo { get; set; }
    public Cfg.EscalaProbabilidad? EscalaProbabilidad { get; set; }
    public Cfg.EscalaImpacto? EscalaImpacto { get; set; }
    public Cfg.UmbralRiesgo? UmbralRiesgo { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class PlanAccion : SoftDeletableEntity
{
    public long PlanAccionId { get; set; }
    public long RiesgoId { get; set; }
    public short OrdenVisual { get; set; } = 1;
    public string Descripcion { get; set; } = string.Empty;
    public string ResponsableTexto { get; set; } = string.Empty;
    public DateOnly? FechaCompromiso { get; set; }
    public short AvancePct { get; set; }
    public string EstadoAccion { get; set; } = "Pendiente";

    public Riesgo? Riesgo { get; set; }
    public ICollection<PlanAccionEvidencia> Evidencias { get; set; } = new List<PlanAccionEvidencia>();
}

public sealed class PlanAccionEvidencia : AuditableEntity, ILogicalDeletable
{
    public long PlanAccionEvidenciaId { get; set; }
    public long PlanAccionId { get; set; }
    public long ArchivoId { get; set; }
    public string? Comentario { get; set; }
    public long UsuarioId { get; set; }
    public bool Eliminado { get; set; }
    public long? UsuarioEliminacion { get; set; }
    public DateTimeOffset? FechaEliminacion { get; set; }

    public PlanAccion? PlanAccion { get; set; }
    public Archivo? Archivo { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class RiesgoSugerencia : SoftDeletableEntity
{
    public long RiesgoSugerenciaId { get; set; }
    public string? Codigo { get; set; }
    public string EtapasJson { get; set; } = "[]";
    public string ZonasJson { get; set; } = "[]";
    public string CategoriasJson { get; set; } = "[]";
    public string Causa { get; set; } = string.Empty;
    public string Evento { get; set; } = string.Empty;
    public string Consecuencia { get; set; } = string.Empty;
    public long EscalaProbabilidadId { get; set; }
    public long EscalaImpactoId { get; set; }

    public Cfg.EscalaProbabilidad? EscalaProbabilidad { get; set; }
    public Cfg.EscalaImpacto? EscalaImpacto { get; set; }
}

public sealed class Compromiso : SoftDeletableEntity
{
    public long CompromisoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public long ProyectoGestionId { get; set; }
    public string TipoCompromiso { get; set; } = "Compromiso";
    public string Problema { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string ResponsableTexto { get; set; } = string.Empty;
    public DateOnly FechaCompromiso { get; set; }
    public string EstadoCompromiso { get; set; } = "Pendiente";
    public DateOnly FechaRegistro { get; set; }
    public long UsuarioId { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Sec.Usuario? Usuario { get; set; }
    public ICollection<CompromisoHistorial> Historiales { get; set; } = new List<CompromisoHistorial>();
    public ICollection<CompromisoEvidencia> Evidencias { get; set; } = new List<CompromisoEvidencia>();
}

public sealed class CompromisoHistorial : AuditableEntity
{
    public long CompromisoHistorialId { get; set; }
    public long CompromisoId { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = string.Empty;
    public string? Comentario { get; set; }
    public long UsuarioId { get; set; }

    public Compromiso? Compromiso { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class CompromisoEvidencia : AuditableEntity, ILogicalDeletable
{
    public long CompromisoEvidenciaId { get; set; }
    public long CompromisoId { get; set; }
    public long ArchivoId { get; set; }
    public long UsuarioId { get; set; }
    public bool Eliminado { get; set; }
    public long? UsuarioEliminacion { get; set; }
    public DateTimeOffset? FechaEliminacion { get; set; }

    public Compromiso? Compromiso { get; set; }
    public Archivo? Archivo { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class Alerta : AuditableEntity
{
    public long AlertaId { get; set; }
    public long TipoAlertaId { get; set; }
    public string Severidad { get; set; } = "Media";
    public long ProyectoGestionId { get; set; }
    public long? RiesgoId { get; set; }
    public long? PlanAccionId { get; set; }
    public long? HitoId { get; set; }
    public long? ContrasteFuenteId { get; set; }
    public string Texto { get; set; } = string.Empty;
    public string Situacion { get; set; } = string.Empty;
    public DateOnly? FechaReferencia { get; set; }
    public DateOnly FechaCorte { get; set; }
    public string ClaveDeduplicacion { get; set; } = string.Empty;
    public bool Vigente { get; set; } = true;
    public DateTimeOffset? FechaResolucion { get; set; }

    public Cfg.TipoAlerta? TipoAlerta { get; set; }
    public ProyectoGestion? ProyectoGestion { get; set; }
    public Riesgo? Riesgo { get; set; }
    public PlanAccion? PlanAccion { get; set; }
    public Hito? Hito { get; set; }
    public ContrasteFuente? ContrasteFuente { get; set; }
}

public sealed class Notificacion : AuditableEntity
{
    public long NotificacionId { get; set; }
    public long? AlertaId { get; set; }
    public long UsuarioId { get; set; }
    public string Canal { get; set; } = "IN_APP";
    public string Titulo { get; set; } = string.Empty;
    public string Cuerpo { get; set; } = string.Empty;
    public DateTimeOffset FechaEnvio { get; set; }

    public Alerta? Alerta { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class NotificacionLectura : AuditableEntity
{
    public long NotificacionId { get; set; }
    public long UsuarioId { get; set; }
    public DateTimeOffset FechaLectura { get; set; }

    public Notificacion? Notificacion { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class GeneracionAyudaMemoria : AuditableEntity
{
    public long GeneracionAyudaMemoriaId { get; set; }
    public long ProyectoGestionId { get; set; }
    public long PlantillaDocumentoId { get; set; }
    public long TipoExportacionId { get; set; }
    public long FormatoReporteId { get; set; }
    public string CodigoVerificacion { get; set; } = string.Empty;
    public string HashSha256 { get; set; } = string.Empty;
    public DateOnly FechaCorte { get; set; }
    public long UsuarioId { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public Cfg.PlantillaDocumento? PlantillaDocumento { get; set; }
    public Cfg.TipoExportacion? TipoExportacion { get; set; }
    public Cfg.FormatoReporte? FormatoReporte { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class Exportacion : AuditableEntity
{
    public long ExportacionId { get; set; }
    public string CodigoVerificacion { get; set; } = string.Empty;
    public long TipoExportacionId { get; set; }
    public string Etiqueta { get; set; } = string.Empty;
    public long FormatoReporteId { get; set; }
    public string FiltrosJson { get; set; } = "{}";
    public int? FilasExportadas { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public DateOnly FechaCorte { get; set; }
    public long? UnidadOrganicaId { get; set; }
    public long UsuarioId { get; set; }

    public Cfg.TipoExportacion? TipoExportacion { get; set; }
    public Cfg.FormatoReporte? FormatoReporte { get; set; }
    public Sec.UnidadOrganica? UnidadOrganica { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class CorteCerrado : AuditableEntity
{
    public long CorteCerradoId { get; set; }
    public string TipoCorte { get; set; } = "SEMANAL";
    public string PeriodoClave { get; set; } = string.Empty;
    public DateTimeOffset FechaApertura { get; set; }
    public DateTimeOffset FechaCierre { get; set; }
    public bool CerradoAutomatico { get; set; } = true;
}

public sealed class ProyeccionMensual : SoftDeletableEntity
{
    public long ProyeccionMensualId { get; set; }
    public long ProyectoGestionId { get; set; }
    public string AnioMes { get; set; } = string.Empty;
    public decimal? AvanceFisicoEsperado { get; set; }
    public decimal DevengadoProyectado { get; set; }
    public DateOnly FechaRegistro { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
    public ICollection<ProyeccionMensualSemana> Semanas { get; set; } = new List<ProyeccionMensualSemana>();
}

public sealed class ProyeccionMensualSemana : AuditableEntity
{
    public long ProyeccionSemanaId { get; set; }
    public long ProyeccionMensualId { get; set; }
    public DateOnly FechaCorteSemanal { get; set; }
    public decimal? AvanceFisicoEsperado { get; set; }
    public string HitoActividadClave { get; set; } = string.Empty;
    public byte OrdenSemana { get; set; }

    public ProyeccionMensual? ProyeccionMensual { get; set; }
}

public sealed class CartaFianza : SoftDeletableEntity
{
    public long CartaFianzaId { get; set; }
    public long ProyectoGestionId { get; set; }
    public string TipoCartaFianza { get; set; } = string.Empty;
    public string OrigenGarantia { get; set; } = string.Empty;
    public string EmpresaEmisora { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public DateOnly FechaVencimiento { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
}

public sealed class Valorizacion : SoftDeletableEntity
{
    public long ValorizacionId { get; set; }
    public long ProyectoGestionId { get; set; }
    public int NumeroValorizacion { get; set; }
    public string PeriodoEtiqueta { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public string EstadoValorizacion { get; set; } = "EN_TRAMITE";
    public DateOnly? FechaPago { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
}

public sealed class DestrabeFicha : SoftDeletableEntity
{
    public long DestrabeFichaId { get; set; }
    public long ProyectoGestionId { get; set; }
    public string Cui { get; set; } = string.Empty;
    public string EstadoObra { get; set; } = "Paralizada";
    public string? SubEstado { get; set; }
    public string? Motivo { get; set; }
    public string? HitoActual { get; set; }
    public string? FechaParalizacion { get; set; }
    public string? FechaEstimadaDestrabe { get; set; }
    public string? EstadoSituacional { get; set; }
    public string? AccionesDestrabe { get; set; }
    public string? AccionesReactivacion { get; set; }
    public string? Responsable { get; set; }
    public decimal? PresupuestoNecesario2027 { get; set; }
    public decimal? Apm2027 { get; set; }
    public string? ProcesoSeleccionJson { get; set; }
    public string? MotivoInclusionRetiro { get; set; }
    public DateOnly FechaActualizacion { get; set; }

    public ProyectoGestion? ProyectoGestion { get; set; }
}

public sealed class DestrabeCarga : AuditableEntity
{
    public long DestrabeCargaId { get; set; }
    public string ArchivoNombre { get; set; } = string.Empty;
    public string HojaNombre { get; set; } = string.Empty;
    public string UsuarioNombre { get; set; } = string.Empty;
    public int TotalFilas { get; set; }
    public int FilasAplicadas { get; set; }
    public int FilasOmitidas { get; set; }
    public DateTimeOffset FechaCarga { get; set; }
}
