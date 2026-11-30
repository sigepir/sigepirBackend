using PNSR.SGPI.Domain.Entities.Cfg;
using PNSR.SGPI.Domain.Services;
using Xunit;

namespace PNSR.SGPI.Domain.Tests;

public sealed class AlertEvaluationServiceTests
{
    private readonly AlertEvaluationService _sut = new(new RiskScoringService(), new ProjectProjectionService());

    [Fact]
    public void EvaluateAll_GeneratesAll12AlertCodesWithCorrectFkLinks()
    {
        var corte = new DateOnly(2026, 11, 17);
        var config = new AlertEvaluationConfig(
            FechaCorte: corte,
            AnioFiscal: 2026,
            UmbralLlegaFisicoPct: 99.5m,
            DiasA02Alta: 5,
            DiasA08SinRevision: 7,
            DiasA16SinRespuestaUpp: 3,
            DiasA17PorValidar: 3,
            FallbackAnticipacionDias: 15,
            UmbralRiesgoVigente: new UmbralRiesgo { UmbralRiesgoId = 1, CorteBajaMax = 0.050m, CorteAltaMin = 0.180m },
            AnticipacionPorUnidad: new Dictionary<long, (int, int)> { [1] = (15, 5) },
            AnticipacionPorProyecto: new Dictionary<long, (int, int)>());

        // Proyecto 1: A01, A02, A05, A06, A07, A08, A09, A15, A16, A17, A18
        var p1 = new AlertProjectInput(
            ProyectoGestionId: 10, Cui: "9100101", UnidadOrganicaId: 1,
            CulminaAnioVigente: "Sí", EsMultianualSiguiente: false,
            Pim: 1_000_000m, Devengado: 500_000m, DevengadoMensual: 50_000m,
            AvanceFisicoReal: 50m, RitmoSemanal: 1.0m, // No llega al 31/12 => A09
            UltimaRevisionRiesgos: new DateOnly(2026, 11, 01), // > 7 días => A08
            Hitos:
            [
                new(101, "Hito vencido", new DateOnly(2026, 11, 10), null, "Pendiente"),   // A01
                new(102, "Hito próximo", new DateOnly(2026, 11, 20), null, "Pendiente")    // A02 (Alta <= 5d)
            ],
            Riesgos:
            [
                // A05 (ALTA sin acciones) + A15 (CRITICO) + A17 (Por validar > 3d)
                new(201, "R-0001", 101, "Evento crítico", 0.9m, 0.8m, false, "IDENTIFICADO", "Por validar", null, new DateOnly(2026, 11, 01), null, []),
                // A06 (Acción vencida) + A07 (Acción por vencer)
                new(202, "R-0002", null, "Evento con acciones", 0.5m, 0.2m, true, "EN_TRATAMIENTO", "Validado", null, new DateOnly(2026, 11, 01), null,
                [
                    new(301, "Acción vencida", new DateOnly(2026, 11, 15), "Pendiente"),
                    new(302, "Acción por vencer", new DateOnly(2026, 11, 20), "En curso")
                ]),
                // A16 (Propuesto UPP > 3 días)
                new(203, "R-0003", null, "Notificación UPP", 0.5m, 0.2m, true, "PROPUESTO", null, null, new DateOnly(2026, 11, 10), null, [])
            ],
            Contrastes:
            [
                // A18 (Discrepancia D3 pendiente)
                new(401, 50m, 62m, 12m, 5m, true, "PENDIENTE", "PNSR_CAPTURA")
            ]);

        // Proyecto 2: A04 (Culmina = No, no multianual, sin riesgos activos)
        var p2 = new AlertProjectInput(
            ProyectoGestionId: 20, Cui: "9100102", UnidadOrganicaId: 1,
            CulminaAnioVigente: "No", EsMultianualSiguiente: false,
            Pim: 500_000m, Devengado: 400_000m, DevengadoMensual: 50_000m,
            AvanceFisicoReal: 80m, RitmoSemanal: 2.0m,
            UltimaRevisionRiesgos: corte,
            Hitos: [], Riesgos: [], Contrastes: []);

        var alerts = _sut.EvaluateAll([p1, p2], config);
        var codes = alerts.Select(a => a.TipoAlertaCodigo).ToHashSet();

        foreach (var expected in new[] { "A01", "A02", "A04", "A05", "A06", "A07", "A08", "A09", "A15", "A16", "A17", "A18" })
        {
            Assert.Contains(expected, codes);
        }

        Assert.Equal(101L, alerts.First(a => a.TipoAlertaCodigo == "A01").HitoId);
        Assert.Equal("Alta", alerts.First(a => a.TipoAlertaCodigo == "A02").Severidad);
        Assert.Equal(301L, alerts.First(a => a.TipoAlertaCodigo == "A06").PlanAccionId);
        Assert.Equal(302L, alerts.First(a => a.TipoAlertaCodigo == "A07").PlanAccionId);
        Assert.Equal(401L, alerts.First(a => a.TipoAlertaCodigo == "A18").ContrasteFuenteId);
    }
}
