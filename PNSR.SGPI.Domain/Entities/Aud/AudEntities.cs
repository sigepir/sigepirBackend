using PNSR.SGPI.Domain.Common;

namespace PNSR.SGPI.Domain.Entities.Aud;

/// <summary>
/// Bitácora inmutable append-only de auditoría integral (Decisión D6).
/// </summary>
public sealed class EventoAuditoria : AuditableEntity
{
    public long EventoId { get; set; }
    public Guid CorrelacionId { get; set; }
    public long? UsuarioId { get; set; }
    public string? UsuarioCorreo { get; set; }
    public string? IpOrigen { get; set; }
    public string? AgenteNavegador { get; set; }
    public string EsquemaEntidad { get; set; } = string.Empty;
    public string NombreEntidad { get; set; } = string.Empty;
    public string EntidadId { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string? ValoresAntesJson { get; set; }
    public string? ValoresDespuesJson { get; set; }

    public Sec.Usuario? Usuario { get; set; }
}

public sealed class SesionAuditoria : AuditableEntity
{
    public long SesionAuditoriaId { get; set; }
    public long? UsuarioId { get; set; }
    public string CorreoIntento { get; set; } = string.Empty;
    public string EventoSesion { get; set; } = string.Empty;
    public string? IpOrigen { get; set; }
    public string? AgenteNavegador { get; set; }
    public string? Detalle { get; set; }

    public Sec.Usuario? Usuario { get; set; }
}

public sealed class AccesoDenegado : AuditableEntity
{
    public long AccesoDenegadoId { get; set; }
    public Guid CorrelacionId { get; set; }
    public long? UsuarioId { get; set; }
    public string RutaEndpoint { get; set; } = string.Empty;
    public string MetodoHttp { get; set; } = string.Empty;
    public string? PermisoFaltante { get; set; }
    public string? IpOrigen { get; set; }

    public Sec.Usuario? Usuario { get; set; }
}
