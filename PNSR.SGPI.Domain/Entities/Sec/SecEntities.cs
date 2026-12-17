using PNSR.SGPI.Domain.Common;

namespace PNSR.SGPI.Domain.Entities.Sec;

public sealed class UnidadOrganica : SoftDeletableEntity
{
    public long UnidadOrganicaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Sigla { get; set; } = string.Empty;
    public long TipoUnidadId { get; set; }
    public long? UnidadOrganicaIdPadre { get; set; }
    public bool EsUnidadConsulta { get; set; }

    public Cfg.TipoUnidad? TipoUnidad { get; set; }
    public UnidadOrganica? UnidadPadre { get; set; }
    public ICollection<UnidadOrganica> Subunidades { get; set; } = new List<UnidadOrganica>();
}

public sealed class Usuario : SoftDeletableEntity
{
    public long UsuarioId { get; set; }
    public string? CodigoExterno { get; set; }
    public string Correo { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Cargo { get; set; } = string.Empty;
    public long UnidadOrganicaId { get; set; }
    public string? Subunidad { get; set; }
    public bool EsValidador { get; set; }
    public bool EsCoordinador { get; set; }
    public bool OcultoSelector { get; set; }
    public string PreferenciaNav { get; set; } = "fijo";
    public string? HashContrasena { get; set; }
    public DateTimeOffset? FechaUltimoAcceso { get; set; }

    public UnidadOrganica? UnidadOrganica { get; set; }
    public ICollection<UsuarioRol> UsuarioRoles { get; set; } = new List<UsuarioRol>();
    public ICollection<UsuarioUnidad> UsuarioUnidades { get; set; } = new List<UsuarioUnidad>();
}

public sealed class PoliticaContrasena : SoftDeletableEntity
{
    public long PoliticaContrasenaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int LongitudMinima { get; set; } = 10;
    public bool RequiereMayuscula { get; set; } = true;
    public bool RequiereNumero { get; set; } = true;
    public bool RequiereSimbolo { get; set; } = true;
    public int CaducidadDias { get; set; } = 90;
    public int MaxIntentosFallidos { get; set; } = 5;
    public int BloqueoMinutos { get; set; } = 15;
}

public sealed class Rol : SoftDeletableEntity
{
    public long RolId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string CodigoFront { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string AlcanceDefecto { get; set; } = "UNIDAD";
    public long PoliticaContrasenaId { get; set; }

    public PoliticaContrasena? PoliticaContrasena { get; set; }
    public ICollection<RolPermiso> RolPermisos { get; set; } = new List<RolPermiso>();
}

public sealed class Permiso : SoftDeletableEntity
{
    public long PermisoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

public sealed class RolPermiso : SoftDeletableEntity
{
    public long RolPermisoId { get; set; }
    public long RolId { get; set; }
    public long PermisoId { get; set; }

    public Rol? Rol { get; set; }
    public Permiso? Permiso { get; set; }
}

public sealed class UsuarioRol : SoftDeletableEntity
{
    public long UsuarioRolId { get; set; }
    public long UsuarioId { get; set; }
    public long RolId { get; set; }
    public DateOnly FechaInicioVigencia { get; set; }
    public DateOnly? FechaFinVigencia { get; set; }

    public Usuario? Usuario { get; set; }
    public Rol? Rol { get; set; }
}

public sealed class UsuarioUnidad : SoftDeletableEntity
{
    public long UsuarioUnidadId { get; set; }
    public long UsuarioId { get; set; }
    public long UnidadOrganicaId { get; set; }
    public string Alcance { get; set; } = "UNIDAD";
    public bool PuedeValidar { get; set; }
    public DateOnly? FechaFinVigencia { get; set; }
    public bool EsSoloLectura { get; set; }

    public Usuario? Usuario { get; set; }
    public UnidadOrganica? UnidadOrganica { get; set; }
}

public sealed class Menu : SoftDeletableEntity
{
    public long MenuId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Seccion { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
    public string Ruta { get; set; } = string.Empty;
    public string Icono { get; set; } = string.Empty;
    public string? ClaseIcono { get; set; }
    public string? TipoBadge { get; set; }
    public long? MenuIdPadre { get; set; }
    public long? PermisoId { get; set; }
    public int OrdenVisual { get; set; } = 10;
    public bool VisibleDefecto { get; set; } = true;

    public Menu? MenuPadre { get; set; }
    public Permiso? Permiso { get; set; }
}

public sealed class Sesion : AuditableEntity
{
    public long SesionId { get; set; }
    public long UsuarioId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string? IpOrigen { get; set; }
    public string? AgenteNavegador { get; set; }
    public DateTimeOffset FechaEmision { get; set; }
    public DateTimeOffset FechaExpiracion { get; set; }
    public DateTimeOffset? FechaRevocacion { get; set; }
    public string? MotivoRevocacion { get; set; }

    public Usuario? Usuario { get; set; }
}
