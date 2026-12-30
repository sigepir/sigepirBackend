using PNSR.SGPI.Infrastructure.ExternalServices;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class PnsrMonitoreoUpdateInfoTests
{
    private static readonly TimeZoneInfo PeruTz = PnsrMonitoreoService.ResolvePeruTimeZone("America/Lima");

    [Fact]
    public void ResolveProjectUpdateInfo_WithoutLocalChanges_ReturnsSspScheduledTimeInPeru()
    {
        // 13:20 hora Perú = 18:20 UTC
        var sspUtc = new DateTimeOffset(2026, 12, 30, 18, 20, 0, TimeSpan.Zero);

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspUtc,
            localUpdatedAtUtc: null,
            localFuente: null,
            localFuenteCodigo: null,
            localModulo: null,
            PeruTz);

        Assert.Equal("SSP", info.Fuente);
        Assert.Equal("SSP", info.FuenteCodigo);
        Assert.Null(info.Modulo);
        Assert.Equal("30/12/2026, 13:20", info.FechaFormateada);
        Assert.Equal("2026-12-30T13:20:00-05:00", info.FechaHora);
        Assert.Equal("Actualizado al 30/12/2026, 13:20 – Fuente: SSP", info.Texto);
    }

    [Fact]
    public void ResolveProjectUpdateInfo_WhenObrasParalizadasIsNewer_ReturnsObrasParalizadasSource()
    {
        var sspUtc = new DateTimeOffset(2026, 12, 30, 18, 20, 0, TimeSpan.Zero);
        // Carga de obras paralizadas a las 15:45 Perú (20:45 UTC)
        var destrabeUtc = new DateTimeOffset(2026, 12, 30, 20, 45, 12, TimeSpan.Zero);

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspUtc,
            destrabeUtc,
            "Obras paralizadas",
            "OBRAS_PARALIZADAS",
            "Destrabe",
            PeruTz);

        Assert.Equal("Obras paralizadas", info.Fuente);
        Assert.Equal("OBRAS_PARALIZADAS", info.FuenteCodigo);
        Assert.Equal("Destrabe", info.Modulo);
        Assert.Equal("30/12/2026, 15:45", info.FechaFormateada);
        Assert.Equal("Actualizado al 30/12/2026, 15:45 – Fuente: Obras paralizadas", info.Texto);
    }

    [Fact]
    public void ResolveProjectUpdateInfo_WhenUserRecordInSigepirIsNewer_ReturnsSigepirSource()
    {
        var sspUtc = new DateTimeOffset(2026, 12, 30, 11, 0, 0, TimeSpan.Zero); // 06:00 Perú
        // Usuario registra riesgo a las 09:15 Perú (14:15 UTC)
        var riesgoUtc = new DateTimeOffset(2026, 12, 30, 14, 15, 0, TimeSpan.Zero);

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspUtc,
            riesgoUtc,
            "SIGEPIR",
            "SIGEPIR",
            "Riesgos",
            PeruTz);

        Assert.Equal("SIGEPIR", info.Fuente);
        Assert.Equal("SIGEPIR", info.FuenteCodigo);
        Assert.Equal("Riesgos", info.Modulo);
        Assert.Equal("30/12/2026, 09:15", info.FechaFormateada);
        Assert.Equal("Actualizado al 30/12/2026, 09:15 – Fuente: SIGEPIR", info.Texto);
    }

    [Fact]
    public void ResolveProjectUpdateInfo_WhenSspSnapshotIsNewerThanLocalRecord_ReturnsSspSource()
    {
        var riesgoAyerUtc = new DateTimeOffset(2026, 12, 29, 22, 0, 0, TimeSpan.Zero);
        var sspHoyUtc = new DateTimeOffset(2026, 12, 30, 18, 20, 0, TimeSpan.Zero); // 13:20 Perú

        var info = PnsrMonitoreoService.ResolveProjectUpdateInfo(
            sspHoyUtc,
            riesgoAyerUtc,
            "SIGEPIR",
            "SIGEPIR",
            "Riesgos",
            PeruTz);

        Assert.Equal("SSP", info.Fuente);
        Assert.Equal("SSP", info.FuenteCodigo);
        Assert.Null(info.Modulo);
        Assert.Equal("Actualizado al 30/12/2026, 13:20 – Fuente: SSP", info.Texto);
    }
}
