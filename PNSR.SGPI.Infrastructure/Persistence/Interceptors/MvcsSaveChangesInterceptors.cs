using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Common;
using PNSR.SGPI.Domain.Entities.Aud;

namespace PNSR.SGPI.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Intercepta eliminaciones físicas (DELETE) sobre ISoftDeletableEntity y las convierte
/// en eliminación lógica estricta (Eliminado = 'S', Activo = 'N', UsuarioEliminacion, FechaEliminacion).
/// </summary>
public sealed class SoftDeleteSaveChangesInterceptor(
    ICurrentUserService currentUser,
    TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplySoftDelete(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplySoftDelete(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    internal void ApplySoftDelete(DbContext? context)
    {
        if (context is null) return;
        var now = timeProvider.GetUtcNow();

        foreach (var entry in context.ChangeTracker.Entries<ILogicalDeletable>())
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.Eliminado = true;
                if (entry.Entity is ISoftDeletableEntity soft)
                    soft.Activo = false;
                entry.Entity.UsuarioEliminacion = currentUser.UsuarioId;
                entry.Entity.FechaEliminacion = now;
            }
        }
    }
}

/// <summary>
/// Rellena automáticamente las 4 columnas obligatorias MVCS (LI-OTI.001 §3.8)
/// e incrementa VersionRegistro en modificaciones.
/// </summary>
public sealed class AuditFieldsSaveChangesInterceptor(
    ICurrentUserService currentUser,
    TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplyAuditFields(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditFields(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    internal void ApplyAuditFields(DbContext? context)
    {
        if (context is null) return;
        var now = timeProvider.GetUtcNow();

        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.UsuarioCreacion ??= currentUser.UsuarioId;
                if (entry.Entity.FechaCreacion == default)
                    entry.Entity.FechaCreacion = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UsuarioModificacion = currentUser.UsuarioId;
                entry.Entity.FechaModificacion = now;

                if (entry.Entity is ISoftDeletableEntity soft)
                {
                    soft.VersionRegistro += 1;
                }
            }
        }
    }
}

/// <summary>
/// Registra eventos inmutables en [Aud].[Eventos] para toda mutación en Sec, Cfg y App (Decisión D6).
/// Resuelve también las PK autogeneradas (IDENTITY) en SavedChanges/SavedChangesAsync para no registrar EntidadId = "0".
/// </summary>
public sealed class AuditEventSaveChangesInterceptor(
    ICurrentUserService currentUser,
    TimeProvider timeProvider) : SaveChangesInterceptor
{
    private static readonly HashSet<string> AuditedSchemas = new(StringComparer.OrdinalIgnoreCase)
    {
        "App", "Cfg", "Sec"
    };

    private readonly List<(EntityEntry Entry, EventoAuditoria Audit)> _pendingIdentityAudits = [];
    internal IReadOnlyList<(EntityEntry Entry, EventoAuditoria Audit)> PendingIdentityAudits => _pendingIdentityAudits;
    private bool _writingDeferredAudits;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (!_writingDeferredAudits)
            AppendAuditEvents(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (!_writingDeferredAudits)
            AppendAuditEvents(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (!_writingDeferredAudits && _pendingIdentityAudits.Count > 0 && eventData.Context is { } ctx)
        {
            ResolveIdentityKeys(ctx);
            _writingDeferredAudits = true;
            try { ctx.SaveChanges(); }
            finally { _writingDeferredAudits = false; _pendingIdentityAudits.Clear(); }
        }
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (!_writingDeferredAudits && _pendingIdentityAudits.Count > 0 && eventData.Context is { } ctx)
        {
            ResolveIdentityKeys(ctx);
            _writingDeferredAudits = true;
            try { await ctx.SaveChangesAsync(cancellationToken); }
            finally { _writingDeferredAudits = false; _pendingIdentityAudits.Clear(); }
        }
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    internal void ResolveIdentityKeys(DbContext ctx)
    {
        foreach (var (entry, audit) in _pendingIdentityAudits)
        {
            var realPk = string.Join(",", entry.Properties.Where(p => p.Metadata.IsPrimaryKey()).Select(p => p.CurrentValue?.ToString() ?? "0"));
            audit.EntidadId = realPk;
            audit.ValoresDespuesJson = SerializeProperties(entry, original: false);
            ctx.Set<EventoAuditoria>().Add(audit);
        }
    }

    internal void AppendAuditEvents(DbContext? context)
    {
        if (context is null) return;

        var now = timeProvider.GetUtcNow();
        var immediateEvents = new List<EventoAuditoria>();

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is EventoAuditoria or SesionAuditoria or AccesoDenegado)
                continue;
            if (entry.State is not (EntityState.Added or EntityState.Modified))
                continue;

            var schema = entry.Metadata.GetSchema() ?? "dbo";
            if (!AuditedSchemas.Contains(schema))
                continue;

            var tableName = entry.Metadata.GetTableName() ?? entry.Entity.GetType().Name;
            var pkProps = entry.Properties.Where(p => p.Metadata.IsPrimaryKey()).ToList();
            var hasTemporaryPk = entry.State == EntityState.Added && pkProps.Any(p => p.IsTemporary || Equals(p.CurrentValue, 0L) || Equals(p.CurrentValue, 0));
            var pk = string.Join(",", pkProps.Select(p => p.CurrentValue?.ToString() ?? "0"));

            var accion = entry.State == EntityState.Added
                ? "INSERT"
                : (entry.Entity is ILogicalDeletable s && s.Eliminado ? "SOFT_DELETE" : "UPDATE");

            var before = entry.State == EntityState.Modified
                ? SerializeProperties(entry, original: true)
                : null;
            var after = SerializeProperties(entry, original: false);

            var audit = new EventoAuditoria
            {
                CorrelacionId = currentUser.CorrelationId,
                UsuarioId = currentUser.UsuarioId,
                UsuarioCorreo = currentUser.Correo,
                IpOrigen = currentUser.IpOrigen,
                AgenteNavegador = currentUser.AgenteNavegador,
                EsquemaEntidad = schema,
                NombreEntidad = tableName,
                EntidadId = pk,
                Accion = accion,
                ValoresAntesJson = before,
                ValoresDespuesJson = after,
                UsuarioCreacion = currentUser.UsuarioId,
                FechaCreacion = now
            };

            if (hasTemporaryPk)
                _pendingIdentityAudits.Add((entry, audit));
            else
                immediateEvents.Add(audit);
        }

        if (immediateEvents.Count > 0)
        {
            context.Set<EventoAuditoria>().AddRange(immediateEvents);
        }
    }

    private static string SerializeProperties(EntityEntry entry, bool original)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var prop in entry.Properties)
        {
            var name = prop.Metadata.Name;
            if (name.Contains("Contrasena", StringComparison.OrdinalIgnoreCase)
                || name.Contains("TokenHash", StringComparison.OrdinalIgnoreCase))
            {
                dict[name] = "***";
                continue;
            }
            dict[name] = original ? prop.OriginalValue : prop.CurrentValue;
        }
        return JsonSerializer.Serialize(dict);
    }
}
