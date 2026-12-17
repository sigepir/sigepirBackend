using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Cfg;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Contador atómico singleton para invalidar al instante (0 s) las cachés locales del geovisor
/// cuando se crea, modifica o elimina un riesgo, priorización, compromiso o alerta.
/// </summary>
public sealed class PnsrMonitoreoCacheInvalidator : IPnsrMonitoreoCacheInvalidator
{
    private long _version = 1;

    public long LocalEnrichmentVersion => Interlocked.Read(ref _version);

    public void InvalidateLocalEnrichment() => Interlocked.Increment(ref _version);
}

/// <summary>
/// Interceptor EF Core que invalida automáticamente la caché de enriquecimiento del geovisor
/// tras confirmar cambios en Riesgos, Priorizaciones, Compromisos, Alertas o UmbralesRiesgo.
/// Usa DbContext.ContextId.InstanceId (en vez de AsyncLocal) para garantizar la propagación entre
/// SavingChangesAsync y SavedChangesAsync incluso con ExecutionStrategy / EnableRetryOnFailure.
/// </summary>
public sealed class PnsrMonitoreoCacheInvalidationInterceptor(
    IPnsrMonitoreoCacheInvalidator invalidator) : SaveChangesInterceptor
{
    private readonly ConcurrentDictionary<Guid, byte> _pendingInvalidations = new();

    private static bool HasMonitoreoRelevantChanges(DbContext? context)
    {
        if (context is null) return false;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            if (entry.Entity is ProyectoGestion or Riesgo or Priorizacion or Compromiso or Alerta or UmbralRiesgo or DestrabeFicha)
                return true;
        }

        return false;
    }

    private void MarkIfRelevant(DbContext? context)
    {
        if (context is null) return;
        if (HasMonitoreoRelevantChanges(context))
            _pendingInvalidations[context.ContextId.InstanceId] = 1;
        else
            _pendingInvalidations.TryRemove(context.ContextId.InstanceId, out _);
    }

    private void CompleteIfPending(DbContext? context, int savedCount)
    {
        if (context is null) return;
        if (_pendingInvalidations.TryRemove(context.ContextId.InstanceId, out _) && savedCount > 0)
            invalidator.InvalidateLocalEnrichment();
    }

    private void ClearPending(DbContext? context)
    {
        if (context is null) return;
        _pendingInvalidations.TryRemove(context.ContextId.InstanceId, out _);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        MarkIfRelevant(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        MarkIfRelevant(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        CompleteIfPending(eventData.Context, result);
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        CompleteIfPending(eventData.Context, result);
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        ClearPending(eventData.Context);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        ClearPending(eventData.Context);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }
}
