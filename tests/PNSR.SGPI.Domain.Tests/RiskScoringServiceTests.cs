using PNSR.SGPI.Domain.Entities.Cfg;
using PNSR.SGPI.Domain.Services;
using Xunit;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Domain.Tests;

public sealed class RiskScoringServiceTests
{
    private readonly RiskScoringService _sut = new();
    private readonly UmbralRiesgo _oece = new() { UmbralRiesgoId = 7, Codigo = "OECE_VIGENTE", CorteBajaMax = 0.050m, CorteAltaMin = 0.180m };

    [Theory]
    [InlineData(0.100, 0.050, true, 0.005, "BAJA", false, "BAJA")]
    [InlineData(0.500, 0.100, true, 0.050, "BAJA", false, "BAJA")]       // Exact boundary 0.050 => BAJA
    [InlineData(0.300, 0.200, true, 0.060, "MODERADA", false, "MODERADA")]
    [InlineData(0.900, 0.200, true, 0.180, "ALTA", false, "ALTA")]       // Exact boundary 0.180 => ALTA
    [InlineData(0.700, 0.400, true, 0.280, "ALTA", false, "ALTA")]       // 0.280 => ALTA
    [InlineData(0.900, 0.800, true, 0.720, "ALTA", true, "CRITICO")]     // S-59: 0.720 => CRITICO por puntaje (> 0.280)
    [InlineData(0.900, 0.200, false, 0.180, "ALTA", true, "CRITICO")]    // ALTA + !mitigable => CRITICO
    [InlineData(0.700, 0.800, false, 0.560, "ALTA", true, "CRITICO")]
    [InlineData(0.500, 0.200, false, 0.100, "MODERADA", false, "MODERADA")] // MODERADA + !mitigable stays MODERADA
    public void Evaluate_MatchesExactOeceFrontRules(
        decimal p, decimal i, bool mitigable,
        decimal expectedScore, string expectedBase, bool expectedCrit, string expectedEff)
    {
        var res = _sut.Evaluate(p, i, mitigable, _oece);

        Assert.Equal(expectedScore, res.Puntaje);
        Assert.Equal(expectedBase, res.NivelBaseCodigo);
        Assert.Equal(expectedCrit, res.EsCritico);
        Assert.Equal(expectedEff, res.NivelEfectivoCodigo);
        Assert.Equal(7L, res.UmbralRiesgoId);
    }

    [Fact]
    public void ResolveStateAndValidate_ThrowsWhenAltaActiveHasNoActions()
    {
        var score = _sut.Evaluate(0.900m, 0.400m, true, _oece);
        var ex = Assert.Throws<DomainRuleException>(() =>
            _sut.ResolveStateAndValidate("IDENTIFICADO", score, accionesCount: 0, isNew: true, registradorEsValidador: false, esNotificacionUpp: false));
        Assert.Equal("RIESGO_ALTA_SIN_PLAN", ex.Code);
    }

    [Fact]
    public void ResolveStateAndValidate_AutoTransitionsIdentificadoWithActionToEnTratamiento()
    {
        var score = _sut.Evaluate(0.700m, 0.400m, true, _oece);
        var (estado, val) = _sut.ResolveStateAndValidate("IDENTIFICADO", score, accionesCount: 1, isNew: true, registradorEsValidador: false, esNotificacionUpp: false);

        Assert.Equal("EN_TRATAMIENTO", estado);
        Assert.Equal("Por validar", val);
    }

    [Fact]
    public void ResolveStateAndValidate_ValidatorCreatesValidatedRisk()
    {
        var score = _sut.Evaluate(0.300m, 0.200m, true, _oece);
        var (estado, val) = _sut.ResolveStateAndValidate("IDENTIFICADO", score, accionesCount: 0, isNew: true, registradorEsValidador: true, esNotificacionUpp: false);

        Assert.Equal("IDENTIFICADO", estado);
        Assert.Equal("Validado", val);
    }
}
