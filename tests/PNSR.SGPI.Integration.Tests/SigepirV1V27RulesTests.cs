using PNSR.SGPI.Domain.Entities.Cfg;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.ExternalServices.Ssp;
using PNSR.SGPI.Infrastructure.Services;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class SigepirV1V27RulesTests
{
    [Fact]
    public void CorteSemanal_MondayBefore0800Peru_IsClosed()
    {
        // Lunes 2026-12-21 07:59 Perú (UTC-5) = 12:59 UTC
        var nowUtc = new DateTimeOffset(2026, 12, 21, 12, 59, 0, TimeSpan.Zero);
        var open = CorteSemanalValidator.IsWeeklyWindowOpen(nowUtc, new HashSet<DateOnly>(), out var reason, out _);
        Assert.False(open);
        Assert.Contains("08:00", reason);
    }

    [Fact]
    public void CorteSemanal_MondayAt0800Peru_IsOpen()
    {
        // Lunes 2026-12-21 08:00 Perú (UTC-5) = 13:00 UTC
        var nowUtc = new DateTimeOffset(2026, 12, 21, 13, 0, 0, TimeSpan.Zero);
        var open = CorteSemanalValidator.IsWeeklyWindowOpen(nowUtc, new HashSet<DateOnly>(), out _, out var friday);
        Assert.True(open);
        Assert.Equal(new DateOnly(2026, 12, 25), friday);
    }

    [Fact]
    public void CorteSemanal_FridayHoliday_ClosesThursdayAt1600Peru()
    {
        // Viernes 2026-12-25 es feriado -> cierra jueves 2026-12-24 a las 16:00 Perú (21:00 UTC)
        var holidays = new HashSet<DateOnly> { new(2026, 12, 25) };

        var thu1559 = new DateTimeOffset(2026, 12, 24, 20, 59, 0, TimeSpan.Zero);
        Assert.True(CorteSemanalValidator.IsWeeklyWindowOpen(thu1559, holidays, out _, out _));

        var thu1600 = new DateTimeOffset(2026, 12, 24, 21, 0, 0, TimeSpan.Zero);
        Assert.False(CorteSemanalValidator.IsWeeklyWindowOpen(thu1600, holidays, out var reason, out _));
        Assert.Contains("24/12/2026", reason);
    }

    [Fact]
    public void AlertEvaluation_EvaluatesA10_A18_A19_A20_A21_AndIgnoresObservedDatesLike2109()
    {
        var svc = new AlertEvaluationService(new RiskScoringService(), new ProjectProjectionService());
        var corte = new DateOnly(2026, 12, 21);
        var umbral = new UmbralRiesgo { CorteBajaMax = 0.05m, CorteAltaMin = 0.18m };

        var proj = new AlertProjectInput(
            ProyectoGestionId: 10,
            Cui: "2259273",
            UnidadOrganicaId: 1,
            CulminaAnioVigente: "Sí",
            EsMultianualSiguiente: false,
            Pim: 1_000_000m,
            Devengado: 900_000m, // 90% financiero
            DevengadoMensual: 75_000m,
            AvanceFisicoReal: 50m, // 50% físico (< 80% de 80% prog -> A10; brecha 40 pts > 15 -> A20)
            RitmoSemanal: 1m,
            UltimaRevisionRiesgos: corte,
            Hitos: [],
            Riesgos: [],
            Contrastes: [],
            AvanceFisicoProg: 80m,
            EstadoObra: "Paralizada · Permanente · Incumplimiento contractual",
            EsParalizada: true,
            CartasFianzaVencimientos:
            [
                new DateOnly(2026, 12, 31), // +10d -> A18
                new DateOnly(2026, 12, 10), // -11d -> A19
                new DateOnly(2109, 7, 26)   // dato observado -> ignorado
            ]);

        var cfg = new AlertEvaluationConfig(
            FechaCorte: corte,
            AnioFiscal: 2026,
            UmbralLlegaFisicoPct: 99.5m,
            DiasA02Alta: 5,
            DiasA08SinRevision: 7,
            DiasA16SinRespuestaUpp: 3,
            DiasA17PorValidar: 3,
            FallbackAnticipacionDias: 15,
            UmbralRiesgoVigente: umbral,
            AnticipacionPorUnidad: new Dictionary<long, (int, int)>(),
            AnticipacionPorProyecto: new Dictionary<long, (int, int)>(),
            UmbralAtrasoPct: 80m,
            UmbralDesfaseFisFinPct: 15m,
            DiasA18CartaFianza: 30);

        var alerts = svc.EvaluateAll([proj], cfg);
        var codes = alerts.Select(a => a.TipoAlertaCodigo).ToHashSet();

        Assert.Contains("A10", codes);
        Assert.Contains("A18", codes);
        Assert.Contains("A19", codes);
        Assert.Contains("A20", codes);
        Assert.Contains("A21", codes);
        Assert.DoesNotContain(alerts, a => a.FechaReferencia?.Year == 2109);
    }

    [Fact]
    public void UtmPeruZone19S_ConvertsToValidPeruWgs84Coordinates()
    {
        // Coordenadas UTM Zona 19S en Puno (ej. Yorohoco A)
        var (lat, lng) = SspMonitoreoSspClient.ConvertUtmPeruToWgs84(395000m, 8295000m, "19");
        Assert.NotNull(lat);
        Assert.NotNull(lng);
        Assert.InRange(lat!.Value, -18.5, -0.0);
        Assert.InRange(lng!.Value, -81.5, -68.5);
    }
}
