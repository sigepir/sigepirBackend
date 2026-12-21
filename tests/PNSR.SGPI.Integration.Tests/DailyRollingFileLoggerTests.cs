using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Api.Logging;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class DailyRollingFileLoggerTests
{
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public void WritesDailyAndErrorLogsWithCorrelationIdAndPurgesExpiredFiles()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"sigepir-log-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Crear archivo antiguo (40 días atrás) que debe purgarse con RetainDays = 30
            var expiredFile = Path.Combine(tempDir, "sigepir-2026-11-01.log");
            File.WriteAllText(expiredFile, "old log");
            var recentFile = Path.Combine(tempDir, "sigepir-2026-12-10.log");
            File.WriteAllText(recentFile, "recent log");

            // 2026-12-21 11:30:00 Perú (UTC-5) = 16:30:00 UTC
            var fakeTime = new FixedTimeProvider(new DateTimeOffset(2026, 12, 21, 16, 30, 0, TimeSpan.Zero));
            var httpAccessor = new HttpContextAccessor
            {
                HttpContext = new DefaultHttpContext()
            };
            httpAccessor.HttpContext.Items["CorrelationId"] = "trace-test-999";

            var opts = new FileLoggingOptions
            {
                Enabled = true,
                Directory = tempDir,
                FilePrefix = "sigepir",
                MinLevel = LogLevel.Information,
                RetainDays = 30,
                SeparateErrorLog = true,
                TimeZoneId = "America/Lima"
            };

            using (var provider = new DailyRollingFileLoggerProvider(opts, tempDir, httpAccessor, fakeTime))
            {
                var appLogger = provider.CreateLogger("PNSR.SGPI.Api.TestController");
                var msLogger = provider.CreateLogger("Microsoft.AspNetCore.Routing.EndpointMiddleware");

                appLogger.LogInformation("Evento informativo de prueba");
                appLogger.LogError(new InvalidOperationException("Fallo controlado"), "Error de negocio");
                msLogger.LogInformation("Ruido framework que debe filtrarse");
                msLogger.LogWarning("Advertencia framework que sí debe registrarse");
            } // Dispose drena la cola asíncrona antes de verificar en disco

            var mainLogPath = Path.Combine(tempDir, "sigepir-2026-12-21.log");
            var errLogPath = Path.Combine(tempDir, "sigepir-errors-2026-12-21.log");

            Assert.True(File.Exists(mainLogPath));
            Assert.True(File.Exists(errLogPath));

            var mainContent = File.ReadAllText(mainLogPath);
            var errContent = File.ReadAllText(errLogPath);

            Assert.Contains("2026-12-21 11:30:00.000 -05:00 [INF] [corr:trace-test-999]", mainContent);
            Assert.Contains("Evento informativo de prueba", mainContent);
            Assert.Contains("Error de negocio", mainContent);
            Assert.Contains("Fallo controlado", mainContent);
            Assert.DoesNotContain("Ruido framework que debe filtrarse", mainContent);
            Assert.Contains("Advertencia framework que sí debe registrarse", mainContent);

            Assert.DoesNotContain("Evento informativo de prueba", errContent);
            Assert.Contains("[ERR] [corr:trace-test-999]", errContent);
            Assert.Contains("Error de negocio", errContent);
            Assert.Contains("Advertencia framework que sí debe registrarse", errContent);

            Assert.False(File.Exists(expiredFile));
            Assert.True(File.Exists(recentFile));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }
}
