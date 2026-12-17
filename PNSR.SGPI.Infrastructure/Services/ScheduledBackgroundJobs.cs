using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Persistence;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// BackgroundService periódico para:
/// 1) Precalentamiento y refresco periódico cada MonitoreoRefreshMinutes (default 10 min) del snapshot
///    nacional SSP (tipo=1) en caché L1 (RAM) + L2 (SQL Server) para el geovisor.
/// 2) Sincronización completa SSP (9 secciones), recálculo de alertas (A01..A18), despacho de notificaciones
///    in-app/correo MVCS y verificación de evidencias (D7) cada 6 horas.
/// </summary>
public sealed class SscpiMaintenanceBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<SspOptions> sspOptionsAccessor,
    IOptions<EmailOptions> emailOptionsAccessor,
    ILogger<SscpiMaintenanceBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan FullMaintenanceInterval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var initScope = scopeFactory.CreateScope();
            var db = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (await db.Database.CanConnectAsync(stoppingToken))
            {
                // 1. Precalentar primero la caché nacional del geovisor (L2 SQL -> L1 RAM o SSP tipo=1)
                var monitoreoService = initScope.ServiceProvider.GetRequiredService<IPnsrMonitoreoService>();
                await monitoreoService.WarmupCarteraNacionalAsync(stoppingToken);

                // 2. Ejecutar el ciclo completo de sincronización SSP si no hubo uno reciente
                var recentCutoff = DateTimeOffset.UtcNow.Subtract(FullMaintenanceInterval);
                var hasRecentSspSync = await db.LotesCarga.AsNoTracking()
                    .AnyAsync(l => l.Fuente != null && l.Fuente.Codigo == "SSP"
                                && l.EstadoLote != null && (l.EstadoLote.Codigo == "EXITOSO" || l.EstadoLote.Codigo == "PARCIAL")
                                && (l.Detalle == null || !l.Detalle.Contains("seed operativa"))
                                && l.FechaInicio >= recentCutoff, stoppingToken);

                if (!hasRecentSspSync)
                {
                    await RunMaintenanceCycleAsync(stoppingToken);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Ciclo inicial de sincronización SSP diferido al temporizador periódico.");
        }

        var monitoreoTask = RunMonitoreoRefreshLoopAsync(stoppingToken);
        var fullMaintenanceTask = RunFullMaintenanceLoopAsync(stoppingToken);
        await Task.WhenAll(monitoreoTask, fullMaintenanceTask);
    }

    private async Task RunMonitoreoRefreshLoopAsync(CancellationToken stoppingToken)
    {
        var refreshMins = Math.Clamp(sspOptionsAccessor.Value.MonitoreoRefreshMinutes, 1, 120);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(refreshMins));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var monitoreoService = scope.ServiceProvider.GetRequiredService<IPnsrMonitoreoService>();
                await monitoreoService.RefreshCarteraNacionalAsync(tipo: 1, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Error en refresco periódico del snapshot nacional SSP para el geovisor.");
            }
        }
    }

    private async Task RunFullMaintenanceLoopAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(FullMaintenanceInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunMaintenanceCycleAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Error en ejecución del job periódico SSCPI.");
            }
        }
    }

    private async Task RunMaintenanceCycleAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var syncService = scope.ServiceProvider.GetRequiredService<ISincronizacionService>();
        var alertaService = scope.ServiceProvider.GetRequiredService<IAlertaService>();
        var notificacionService = scope.ServiceProvider.GetRequiredService<INotificacionService>();
        var archivoService = scope.ServiceProvider.GetRequiredService<IArchivoService>();

        var loteSsp = await syncService.EjecutarSyncAsync("SSP", null, stoppingToken);
        var alertasCount = await alertaService.RecalcularAlertasAsync(stoppingToken);

        var autoEmail = emailOptionsAccessor.Value.Enabled && emailOptionsAccessor.Value.AutoDispatchOnAlertCycle;
        var despacho = await notificacionService.DespacharNotificacionesAlertasAsync(
            new DespachoAlertasRequest(
                SoloCriticas: true,
                EnviarInApp: true,
                EnviarCorreo: autoEmail,
                MaxAlertasPorCorreo: emailOptionsAccessor.Value.MaxAlertsPerDigestEmail),
            stoppingToken);

        var archivosVerificados = await archivoService.VerifyPendingFilesAsync(stoppingToken);

        logger.LogInformation(
            "Job periódico SSCPI completado: {Proyectos} proyectos sincronizados ({Estado}), {Alertas} alertas evaluadas, {InApp} notif. in-app, {Emails} correos ({EmailMode}), {Archivos} evidencias verificadas.",
            loteSsp.RegistrosAplicados, loteSsp.Estado, alertasCount,
            despacho.NotificacionesInAppCreadas, despacho.CorreosEnviados, despacho.ModoEnvio,
            archivosVerificados);
    }
}
