using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.Ext;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// Inicializador exclusivo de entorno Development:
/// 1) Asigna una contraseña inicial hasheada con PBKDF2-SHA256 a los usuarios sembrados por 04-semillas-iniciales.sql
///    que aún tengan HashContrasena = NULL (cumpliendo PoliticasContrasena ESTANDAR y ADMINISTRADOR).
/// 2) Si CacheSspProyectos está vacía y UseMockSsp = true, ejecuta una sincronización inicial para poblar
///    [Ext].[CacheSspProyectos], [App].[ProyectoGestiones] y [Ext].[CacheMefPresupuestos].
/// </summary>
public static class DevDatabaseBootstrap
{
    public static async Task SeedDevelopmentDataAsync(IServiceProvider rootServices, CancellationToken ct = default)
    {
        using var scope = rootServices.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DevDatabaseBootstrap");
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityProvider>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        try
        {
            if (!await db.Database.CanConnectAsync(ct))
            {
                logger.LogWarning("No se pudo conectar a SQL Server en el arranque Dev; omitiendo bootstrap.");
                return;
            }

            // 1. Sembrar contraseña inicial PBKDF2-SHA256 en usuarios sin hash (solo si se configuró en User Secrets / appsettings.Development.json)
            var devPassword = config["DevBootstrap:DefaultPassword"];
            if (!string.IsNullOrWhiteSpace(devPassword))
            {
                var usersWithoutPassword = await db.Usuarios
                    .IgnoreQueryFilters()
                    .Where(u => u.HashContrasena == null || u.HashContrasena == "")
                    .ToListAsync(ct);

                if (usersWithoutPassword.Count > 0)
                {
                    var hash = identity.HashPassword(devPassword);
                    foreach (var u in usersWithoutPassword)
                    {
                        u.HashContrasena = hash;
                    }
                    await db.SaveChangesAsync(ct);
                    logger.LogInformation(
                        "DevBootstrap: contraseña inicial asignada a {Count} usuario(s) en [Sec].[Usuarios].",
                        usersWithoutPassword.Count);
                }
            }

            // 2. Si la caché SSP está vacía, disparar la sincronización inicial en segundo plano
            //    sin bloquear el inicio del servidor HTTP ni /api/v1/auth/login.
            if (!await db.CacheSspProyectos.AnyAsync(ct))
            {
                var scopeFactory = scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>();
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await using var bgScope = scopeFactory.CreateAsyncScope();
                        var bgLogger = bgScope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DevDatabaseBootstrap");
                        var sync = bgScope.ServiceProvider.GetRequiredService<ISincronizacionService>();
                        var lote = await sync.EjecutarSyncAsync("SSP", null, CancellationToken.None);
                        bgLogger.LogInformation(
                            "DevBootstrap (background): sincronización inicial SSP completada ({Applied} proyectos).",
                            lote.RegistrosAplicados);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "DevBootstrap (background): error en sincronización inicial SSP.");
                    }
                });
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "DevBootstrap omitido: asegúrese de ejecutar 01-modelo-datos.sql y 02-semillas-iniciales.sql en BD_SSCPI.");
        }
    }
}
