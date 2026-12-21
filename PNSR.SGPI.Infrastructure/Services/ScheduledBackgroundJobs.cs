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
/// BackgroundService programado en ventanas fijas (por defecto 06:00 a. m. y 01:20 p. m. hora Perú)
/// para evitar la saturación de la API externa SSP-MVCS:
/// 1) Al arrancar IIS: precalienta RAM L1 únicamente desde SQL Server L2 sin llamar al SSP
///    (solo consulta SSP en arranque si la BD está completamente vacía).
/// 2) En cada ventana programada (06:00 y 13:20): refresca el snapshot nacional del Geovisor,
///    sincroniza la cartera completa SSP, recalcula alertas (A01..A18), despacha notificaciones
///    y verifica evidencias pendientes.
/// </summary>
public sealed class SscpiMaintenanceBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<SspOptions> sspOptionsAccessor,
    IOptions<EmailOptions> emailOptionsAccessor,
    TimeProvider timeProvider,
    ILogger<SscpiMaintenanceBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var initScope = scopeFactory.CreateScope();
            var db = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (await db.Database.CanConnectAsync(stoppingToken))
            {
                // 1. Precalentar caché L1 del Geovisor desde SQL Server L2 (sin llamar al SSP si L2 ya existe)
                var monitoreoService = initScope.ServiceProvider.GetRequiredService<IPnsrMonitoreoService>();
                await monitoreoService.WarmupCarteraNacionalAsync(stoppingToken);

                // 2. Solo ejecutar sincronización inicial si la BD está vacía (primer despliegue sin ningún lote SSP)
                var hasAnySspData = await db.CacheSspProyectos.AsNoTracking().AnyAsync(stoppingToken)
                    && await db.LotesCarga.AsNoTracking()
                        .AnyAsync(l => l.Fuente != null && l.Fuente.Codigo == "SSP"
                                    && l.EstadoLote != null && (l.EstadoLote.Codigo == "EXITOSO" || l.EstadoLote.Codigo == "PARCIAL")
                                    && (l.Detalle == null || !l.Detalle.Contains("seed operativa")), stoppingToken);

                if (!hasAnySspData)
                {
                    logger.LogInformation("BD_SIGEPIR sin sincronización SSP previa: ejecutando carga inicial única.");
                    await RunScheduledCycleAsync(stoppingToken);
                }
                else
                {
                    var nextUtc = SspSyncScheduleHelper.GetNextScheduledRunUtc(timeProvider.GetUtcNow(), sspOptionsAccessor.Value);
                    logger.LogInformation(
                        "Arranque SIGEPIR usando datos persistidos en SQL Server (0 llamadas a SSP). Próxima ventana programada: {NextUtc:O} ({Schedule}, hora Perú).",
                        nextUtc, SspSyncScheduleHelper.FormatScheduleSummary(sspOptionsAccessor.Value));
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Precalentamiento inicial diferido hasta la siguiente ventana programada SSP.");
        }

        await RunScheduledSspLoopAsync(stoppingToken);
    }

    private async Task RunScheduledSspLoopAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var nowUtc = timeProvider.GetUtcNow();
            var nextRunUtc = SspSyncScheduleHelper.GetNextScheduledRunUtc(nowUtc, sspOptionsAccessor.Value);
            var delay = nextRunUtc - nowUtc;
            if (delay < TimeSpan.FromSeconds(1))
                delay = TimeSpan.FromSeconds(1);

            logger.LogInformation(
                "Próxima sincronización programada SSP-MVCS en {Hours:00}h {Minutes:00}m ({NextUtc:O}).",
                (int)delay.TotalHours, delay.Minutes, nextRunUtc);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await RunScheduledCycleAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Error en ejecución programada SSP-MVCS; se conserva la información persistida en SQL Server.");
            }
        }
    }

    private async Task RunScheduledCycleAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var monitoreoService = scope.ServiceProvider.GetRequiredService<IPnsrMonitoreoService>();
        var syncService = scope.ServiceProvider.GetRequiredService<ISincronizacionService>();
        var alertaService = scope.ServiceProvider.GetRequiredService<IAlertaService>();
        var notificacionService = scope.ServiceProvider.GetRequiredService<INotificacionService>();
        var archivoService = scope.ServiceProvider.GetRequiredService<IArchivoService>();

        // 1. Actualizar snapshot nacional del Geovisor (L2 SQL + L1 RAM)
        await monitoreoService.RefreshCarteraNacionalAsync(tipo: 1, stoppingToken);

        // 2. Sincronizar cartera completa SSP (proyectos, hitos, cartas fianza)
        var loteSsp = await syncService.EjecutarSyncAsync("SSP", null, stoppingToken);

        // 2.1 Sincronizar procesos de selección SEACE / OECE (paquetes JSON OCDS con validación SHA; 0 descargas si no hay cambios)
        try
        {
            var loteOece = await syncService.EjecutarSyncAsync("SEACE_OECE", null, stoppingToken);
            logger.LogInformation(
                "Sincronización automática SEACE_OECE completada: {Aplicados}/{Leidos} ({Estado}) — {Detalle}",
                loteOece.RegistrosAplicados, loteOece.RegistrosLeidos, loteOece.Estado, loteOece.Detalle);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Sincronización automática SEACE_OECE omitida por error temporal; se conserva la información previa.");
        }

        // 2.2 Sincronizar vistas SQL de solo lectura OGEI (SIAF y SIGA) si están habilitadas en este ambiente
        var siafOgei = scope.ServiceProvider.GetRequiredService<ISiafOgeiViewClient>();
        if (siafOgei.IsEnabled)
        {
            try
            {
                var loteSiaf = await syncService.EjecutarSyncAsync("SIAF_OGEI", null, stoppingToken);
                logger.LogInformation("Sincronización automática SIAF_OGEI completada: {Aplicados}/{Leidos} ({Estado}).",
                    loteSiaf.RegistrosAplicados, loteSiaf.RegistrosLeidos, loteSiaf.Estado);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Sincronización automática SIAF_OGEI omitida por error temporal.");
            }
        }

        var sigaOgei = scope.ServiceProvider.GetRequiredService<ISigaOgeiViewClient>();
        if (sigaOgei.IsEnabled)
        {
            try
            {
                var loteSiga = await syncService.EjecutarSyncAsync("SIGA_OGEI", null, stoppingToken);
                logger.LogInformation("Sincronización automática SIGA_OGEI completada: {Aplicados}/{Leidos} ({Estado}).",
                    loteSiga.RegistrosAplicados, loteSiga.RegistrosLeidos, loteSiga.Estado);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Sincronización automática SIGA_OGEI omitida por error temporal.");
            }
        }

        // 3. Recalcular alertas, despachar notificaciones y verificar evidencias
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
            "Sincronización programada SSP completada: {Proyectos} proyectos ({Estado}), {Alertas} alertas evaluadas, {InApp} notif. in-app, {Emails} correos ({EmailMode}), {Archivos} evidencias verificadas.",
            loteSsp.RegistrosAplicados, loteSsp.Estado, alertasCount,
            despacho.NotificacionesInAppCreadas, despacho.CorreosEnviados, despacho.ModoEnvio,
            archivosVerificados);
    }
}
