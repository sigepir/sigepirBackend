using PNSR.SGPI.Domain.Common;

namespace PNSR.SGPI.Domain.Entities.Cfg;

// =============================================================================
// 22 TABLAS MAESTRAS NORMALIZADAS DEL ESQUEMA [Cfg] (LI-OTI.001 §3.6)
// =============================================================================

public sealed class TipoUnidad : SoftDeletableEntity
{
    public long TipoUnidadId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public sealed class Ubigeo : SoftDeletableEntity
{
    public long UbigeoId { get; set; }
    public string CodigoUbigeo { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Provincia { get; set; } = string.Empty;
    public string Distrito { get; set; } = string.Empty;
    public string ZonaGeografica { get; set; } = string.Empty;
}

public sealed class EtapaProyecto : SoftDeletableEntity
{
    public long EtapaProyectoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; } = 10;
}

public sealed class ModalidadEjecucion : SoftDeletableEntity
{
    public long ModalidadEjecucionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; } = 10;
}

public sealed class EstadoProyecto : SoftDeletableEntity
{
    public long EstadoProyectoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; } = 10;
}

public sealed class MetaPriorizada : SoftDeletableEntity
{
    public long MetaPriorizadaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; } = 10;
}

public sealed class CategoriaRiesgo : SoftDeletableEntity
{
    public long CategoriaRiesgoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; } = 10;
}

public sealed class EscalaProbabilidad : SoftDeletableEntity
{
    public long EscalaProbabilidadId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
    public decimal ValorNumerico { get; set; }
    public decimal ValorOeceBase { get; set; }
    public int OrdenVisual { get; set; }
}

public sealed class EscalaImpacto : SoftDeletableEntity
{
    public long EscalaImpactoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
    public decimal ValorNumerico { get; set; }
    public decimal ValorOeceBase { get; set; }
    public int OrdenVisual { get; set; }
}

public sealed class NivelRiesgo : SoftDeletableEntity
{
    public long NivelRiesgoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class EstadoRiesgo : SoftDeletableEntity
{
    public long EstadoRiesgoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class EstrategiaRiesgo : SoftDeletableEntity
{
    public long EstrategiaRiesgoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class ComponenteObra : SoftDeletableEntity
{
    public long ComponenteObraId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class OrigenRiesgo : SoftDeletableEntity
{
    public long OrigenRiesgoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class TipoAlerta : SoftDeletableEntity
{
    public long TipoAlertaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string SeveridadDefecto { get; set; } = "Media";
    public bool ImplementadaFront { get; set; } = true;

    public ReglaAlerta? ReglaAlerta { get; set; }
}

public sealed class TipoEvidencia : SoftDeletableEntity
{
    public long TipoEvidenciaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class FormatoReporte : SoftDeletableEntity
{
    public long FormatoReporteId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class TipoExportacion : SoftDeletableEntity
{
    public long TipoExportacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int OrdenVisual { get; set; }
}

public sealed class MecanismoFuente : SoftDeletableEntity
{
    public long MecanismoFuenteId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public sealed class EstadoLote : SoftDeletableEntity
{
    public long EstadoLoteId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public sealed class EstadoConciliacion : SoftDeletableEntity
{
    public long EstadoConciliacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public sealed class AccionPriorizacion : SoftDeletableEntity
{
    public long AccionPriorizacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

// =============================================================================
// 6 TABLAS DE CONFIGURACIÓN Y REGLAS VERSIONADAS DEL ESQUEMA [Cfg]
// =============================================================================

public sealed class Parametro : SoftDeletableEntity
{
    public long ParametroId { get; set; }
    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public string TipoValor { get; set; } = "STRING";
    public string Ambito { get; set; } = "GLOBAL";
    public string Descripcion { get; set; } = string.Empty;
    public DateOnly FechaInicioVigencia { get; set; }
    public DateOnly? FechaFinVigencia { get; set; }
}

public sealed class ParametroHistorial : AuditableEntity
{
    public long ParametroHistorialId { get; set; }
    public long ParametroId { get; set; }
    public string? ValorAnterior { get; set; }
    public string ValorNuevo { get; set; } = string.Empty;
    public string? Motivo { get; set; }
    public long? UsuarioId { get; set; }

    public Parametro? Parametro { get; set; }
    public Sec.Usuario? Usuario { get; set; }
}

public sealed class UmbralRiesgo : SoftDeletableEntity
{
    public long UmbralRiesgoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public decimal CorteBajaMax { get; set; } = 0.050m;
    public decimal CorteAltaMin { get; set; } = 0.180m;
    public DateOnly FechaInicioVigencia { get; set; }
    public DateOnly? FechaFinVigencia { get; set; }
}

public sealed class AnticipacionAlerta : SoftDeletableEntity
{
    public long AnticipacionAlertaId { get; set; }
    public long? UnidadOrganicaId { get; set; }
    public long? ProyectoGestionId { get; set; }
    public short DiasHito { get; set; }
    public short DiasAccion { get; set; }

    public Sec.UnidadOrganica? UnidadOrganica { get; set; }
    public App.ProyectoGestion? ProyectoGestion { get; set; }
}

public sealed class ReglaAlerta : SoftDeletableEntity
{
    public long ReglaAlertaId { get; set; }
    public long TipoAlertaId { get; set; }
    public string Severidad { get; set; } = "Media";
    public bool Habilitada { get; set; } = true;
    public string ParametrosJson { get; set; } = "{}";
    public string PlantillaTexto { get; set; } = string.Empty;
    public string PlantillaSituacion { get; set; } = string.Empty;

    public TipoAlerta? TipoAlerta { get; set; }
}

public sealed class PlantillaDocumento : SoftDeletableEntity
{
    public long PlantillaDocumentoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int VersionDocumento { get; set; } = 1;
    public string EstructuraJson { get; set; } = "{}";
    public bool EsVigente { get; set; } = true;
}

public sealed class CalendarioCorte : SoftDeletableEntity
{
    public long CalendarioCorteId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public byte DiaAperturaSemanal { get; set; }
    public string HoraAperturaSemanal { get; set; } = "08:00";
    public byte DiaCierreSemanal { get; set; }
    public string HoraCierreSemanal { get; set; } = "18:00";
    public byte DiasAntesCierreMes { get; set; }
    public string HoraCierreMensual { get; set; } = "18:00";
    public string? FeriadosJson { get; set; }
}
