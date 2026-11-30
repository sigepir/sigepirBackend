using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// BackgroundService periódico para recálculo de alertas (A01..A18) y verificación de integridad de evidencias en Drive (D7).
/// </summary>
public sealed class SscpiMaintenanceBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<SscpiMaintenanceBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var syncService = scope.ServiceProvider.GetRequiredService<ISincronizacionService>();
                var alertaService = scope.ServiceProvider.GetRequiredService<IAlertaService>();
                var archivoService = scope.ServiceProvider.GetRequiredService<IArchivoService>();

                var loteSsp = await syncService.EjecutarSyncAsync("SSP", null, stoppingToken);
                var alertasCount = await alertaService.RecalcularAlertasAsync(stoppingToken);
                var archivosVerificados = await archivoService.VerifyPendingFilesAsync(stoppingToken);

                logger.LogInformation(
                    "Job periódico SSCPI completado: {Proyectos} proyectos sincronizados, {Alertas} alertas evaluadas, {Archivos} evidencias verificadas.",
                    loteSsp.RegistrosAplicados, alertasCount, archivosVerificados);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error en ejecución del job periódico SSCPI.");
            }
        }
    }
}
