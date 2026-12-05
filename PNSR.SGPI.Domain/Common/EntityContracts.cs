namespace PNSR.SGPI.Domain.Common;

/// <summary>
/// Contrato de auditoría obligatoria MVCS (LI-OTI.001 §3.8) presente en las 76 tablas de BD_SSCPI.
/// </summary>
public interface IAuditableEntity
{
    long? UsuarioCreacion { get; set; }
    DateTimeOffset FechaCreacion { get; set; }
    long? UsuarioModificacion { get; set; }
    DateTimeOffset? FechaModificacion { get; set; }
}

/// <summary>
/// Contrato de borrado lógico para tablas puente sin versionado ni estado Activo.
/// </summary>
public interface ILogicalDeletable : IAuditableEntity
{
    bool Eliminado { get; set; }
    long? UsuarioEliminacion { get; set; }
    DateTimeOffset? FechaEliminacion { get; set; }
}

/// <summary>
/// Contrato de eliminación lógica estricta y concurrencia optimista (LI-OTI.001 §3.8).
/// Ninguna entidad editable puede ser eliminada físicamente.
/// </summary>
public interface ISoftDeletableEntity : ILogicalDeletable
{
    bool Activo { get; set; }
    int VersionRegistro { get; set; }
}

public abstract class AuditableEntity : IAuditableEntity
{
    public long? UsuarioCreacion { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public long? UsuarioModificacion { get; set; }
    public DateTimeOffset? FechaModificacion { get; set; }
}

public abstract class SoftDeletableEntity : AuditableEntity, ISoftDeletableEntity
{
    public bool Activo { get; set; } = true;
    public int VersionRegistro { get; set; } = 1;
    public bool Eliminado { get; set; }
    public long? UsuarioEliminacion { get; set; }
    public DateTimeOffset? FechaEliminacion { get; set; }
}

public static class DomainExceptions
{
    public sealed class DomainRuleException(string code, string message) : Exception(message)
    {
        public string Code { get; } = code;
    }

    public sealed class ConcurrencyConflictException(string entityName, string entityId, int expectedVersion, int currentVersion)
        : Exception($"Conflicto de concurrencia optimista en {entityName} ({entityId}). Versión esperada: {expectedVersion}, versión actual: {currentVersion}.")
    {
        public string EntityName { get; } = entityName;
        public string EntityId { get; } = entityId;
        public int ExpectedVersion { get; } = expectedVersion;
        public int CurrentVersion { get; } = currentVersion;
    }

    public sealed class ForbiddenAccessException(string message, string? missingPermission = null) : Exception(message)
    {
        public string? MissingPermission { get; } = missingPermission;
    }

    public sealed class NotFoundException(string entityName, object key)
        : Exception($"No se encontró {entityName} con identificador '{key}'.")
    {
        public string EntityName { get; } = entityName;
        public object Key { get; } = key;
    }
}
