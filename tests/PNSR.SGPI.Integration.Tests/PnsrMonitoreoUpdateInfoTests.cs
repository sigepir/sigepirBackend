using System.Diagnostics;
using PNSR.SGPI.Infrastructure.ExternalServices;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class PnsrMonitoreoUpdateInfoTests
{
    private static readonly TimeZoneInfo PeruTz = PnsrMonitoreoService.ResolvePeruTimeZone("America/Lima");

    [Fact]
    public void ResolveProjectUpdateInfo_WithoutLocalChanges_ReturnsSspScheduledTimeAndPorFuente()
    {
        // 13:20 hora Perú = 18:20 UTC
        var sspUtc = new DateTimeOffset(2026, 12, 30, 18, 20, 0, TimeSpan.Zero);

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspUtc,
            destrabeUpdatedAtUtc: null,
            sigepirUpdatedAtUtc: null,
            sigepirModulo: null,
            PeruTz);

        Assert.Equal("SSP", info.Fuente);
        Assert.Equal("SSP", info.FuenteCodigo);
        Assert.Null(info.Modulo);
        Assert.Equal("30/12/2026, 13:20", info.FechaFormateada);
        Assert.Equal("2026-12-30T13:20:00-05:00", info.FechaHora);
        Assert.Equal("Actualizado al 30/12/2026, 13:20 – Fuente: SSP", info.Texto);

        Assert.Equal("30/12/2026, 13:20", info.PorFuente.Ssp.FechaFormateada);
        Assert.Null(info.PorFuente.ObrasParalizadas);
        Assert.Null(info.PorFuente.Sigepir);
    }

    [Fact]
    public void ResolveProjectUpdateInfo_WhenObrasParalizadasIsNewer_ReturnsObrasParalizadasAndPreservesAllSources()
    {
        var sspUtc = new DateTimeOffset(2026, 12, 30, 18, 20, 0, TimeSpan.Zero); // 13:20 Perú
        var destrabeUtc = new DateTimeOffset(2026, 12, 30, 20, 45, 12, TimeSpan.Zero); // 15:45 Perú
        var riesgoUtc = new DateTimeOffset(2026, 12, 30, 14, 10, 0, TimeSpan.Zero); // 09:10 Perú

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspUtc,
            destrabeUtc,
            riesgoUtc,
            "Riesgos",
            PeruTz);

        Assert.Equal("Obras paralizadas", info.Fuente);
        Assert.Equal("OBRAS_PARALIZADAS", info.FuenteCodigo);
        Assert.Equal("Destrabe", info.Modulo);
        Assert.Equal("30/12/2026, 15:45", info.FechaFormateada);
        Assert.Equal("Actualizado al 30/12/2026, 15:45 – Fuente: Obras paralizadas", info.Texto);

        Assert.Equal("30/12/2026, 13:20", info.PorFuente.Ssp.FechaFormateada);
        Assert.Equal("30/12/2026, 15:45", info.PorFuente.ObrasParalizadas?.FechaFormateada);
        Assert.Equal("30/12/2026, 09:10", info.PorFuente.Sigepir?.FechaFormateada);
        Assert.Equal("Riesgos", info.PorFuente.Sigepir?.Modulo);
    }

    [Fact]
    public void ResolveProjectUpdateInfo_WhenUserRecordInSigepirIsNewer_ReturnsSigepirSource()
    {
        var sspUtc = new DateTimeOffset(2026, 12, 30, 11, 0, 0, TimeSpan.Zero); // 06:00 Perú
        var destrabeUtc = new DateTimeOffset(2026, 12, 30, 13, 0, 0, TimeSpan.Zero); // 08:00 Perú
        var compUtc = new DateTimeOffset(2026, 12, 30, 14, 15, 0, TimeSpan.Zero); // 09:15 Perú

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspUtc,
            destrabeUtc,
            compUtc,
            "Compromisos",
            PeruTz);

        Assert.Equal("SIGEPIR", info.Fuente);
        Assert.Equal("SIGEPIR", info.FuenteCodigo);
        Assert.Equal("Compromisos", info.Modulo);
        Assert.Equal("30/12/2026, 09:15", info.FechaFormateada);
        Assert.Equal("Actualizado al 30/12/2026, 09:15 – Fuente: SIGEPIR", info.Texto);

        Assert.Equal("30/12/2026, 06:00", info.PorFuente.Ssp.FechaFormateada);
        Assert.Equal("30/12/2026, 08:00", info.PorFuente.ObrasParalizadas?.FechaFormateada);
        Assert.Equal("30/12/2026, 09:15", info.PorFuente.Sigepir?.FechaFormateada);
    }

    [Fact]
    public void ResolveProjectUpdateInfo_WhenSspSnapshotIsNewerThanLocalRecords_ReturnsSspAsWinner()
    {
        var riesgoAyerUtc = new DateTimeOffset(2026, 12, 29, 22, 0, 0, TimeSpan.Zero);
        var sspHoyUtc = new DateTimeOffset(2026, 12, 30, 18, 20, 0, TimeSpan.Zero); // 13:20 Perú

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspHoyUtc,
            destrabeUpdatedAtUtc: null,
            sigepirUpdatedAtUtc: riesgoAyerUtc,
            sigepirModulo: "Riesgos",
            PeruTz);

        Assert.Equal("SSP", info.Fuente);
        Assert.Equal("Actualizado al 30/12/2026, 13:20 – Fuente: SSP", info.Texto);
        Assert.Equal("29/12/2026, 17:00", info.PorFuente.Sigepir?.FechaFormateada);
    }

    [Fact]
    public void ResolveProjectUpdateInfo_PerformanceFor2000Projects_CompletesUnder100ms()
    {
        var sspUtc = new DateTimeOffset(2026, 12, 30, 18, 20, 0, TimeSpan.Zero);
        var precomputedSsp = PnsrMonitoreoService.FormatSourceTimestamp(sspUtc, PeruTz);
        var destrabeUtc = new DateTimeOffset(2026, 12, 30, 20, 0, 0, TimeSpan.Zero);
        var sigepirUtc = new DateTimeOffset(2026, 12, 30, 21, 0, 0, TimeSpan.Zero);

        // Warmup JIT
        _ = PnsrMonitoreoService.ResolveProjectUpdateInfo(sspUtc, destrabeUtc, sigepirUtc, "Riesgos", PeruTz, precomputedSsp);

        var sw = Stopwatch.StartNew();
        for (var i = 0; i < 2000; i++)
        {
            var hasDestrabe = i % 10 == 0;
            var hasSigepir = i % 4 == 0;
            var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
                sspUtc,
                hasDestrabe ? destrabeUtc : null,
                hasSigepir ? sigepirUtc : null,
                hasSigepir ? "Riesgos" : null,
                PeruTz,
                precomputedSsp);
            Assert.NotNull(info.PorFuente.Ssp);
        }
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 100, $"La resolución de 2,000 proyectos tardó {sw.ElapsedMilliseconds} ms (límite esperado < 100 ms).");
    }

    [Theory]
    [InlineData(null, "Sin riesgos registrados", "#7F8FA6")]
    [InlineData("BAJA", "Bajo", "#1E8E3E")]
    [InlineData("MODERADA", "Moderado", "#FCBA40")]
    [InlineData("ALTA", "Alto", "#F28C28")]
    [InlineData("CRÍTICO", "Crítico", "#DF1021")]
    [InlineData("CRITICO", "Crítico", "#DF1021")]
    public void RiskDisplayAndColors_MatchS14AndS16Spec(string? rawLevel, string expectedLabel, string expectedHex)
    {
        Assert.Equal(expectedLabel, PnsrMonitoreoService.FormatRiskLevelDisplay(rawLevel));
        var (_, hex) = PnsrMonitoreoService.MapRiskSemaforoAndColor(rawLevel);
        Assert.Equal(expectedHex, hex);
    }

    [Fact]
    public void MatchesRiskLevel_AcceptsDisplayAndLegacyFilterValues()
    {
        Assert.True(PnsrMonitoreoService.MatchesRiskLevel("Sin riesgos registrados", "SIN_RIESGO"));
        Assert.True(PnsrMonitoreoService.MatchesRiskLevel("Sin riesgos registrados", "SIN RIESGOS REGISTRADOS"));
        Assert.True(PnsrMonitoreoService.MatchesRiskLevel("Crítico", "CRITICO"));
        Assert.True(PnsrMonitoreoService.MatchesRiskLevel("Alto", "ALTA"));
        Assert.True(PnsrMonitoreoService.MatchesRiskLevel("Alto", "ALTOS"));
        Assert.True(PnsrMonitoreoService.MatchesRiskLevel("Moderado", "MODERADA"));
        Assert.True(PnsrMonitoreoService.MatchesRiskLevel("Bajo", "BAJA"));
    }

    [Fact]
    public void ExtractDevengadoAcumulado_PrefersSsiMefAndFallsBackToSsp()
    {
        var jsonBoth = """{"ssp":{"devengadoAcumulado":1200000.50},"ssiMef":{"devengadoAcumulado":3765618.73}}""";
        var jsonOnlySsp = """{"ssp":{"devengadoAcumulado":64000.00}}""";

        Assert.Equal(3765618.73m, PnsrMonitoreoService.ExtractDevengadoAcumulado(jsonBoth));
        Assert.Equal(64000.00m, PnsrMonitoreoService.ExtractDevengadoAcumulado(jsonOnlySsp));
        Assert.Null(PnsrMonitoreoService.ExtractDevengadoAcumulado(null));
    }
}
