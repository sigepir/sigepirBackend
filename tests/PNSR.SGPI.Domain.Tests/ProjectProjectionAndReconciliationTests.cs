using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Domain.ValueObjects;
using Xunit;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Domain.Tests;

public sealed class ProjectProjectionAndReconciliationTests
{
    private readonly ProjectProjectionService _proj = new();
    private readonly ProgressReconciliationService _recon = new();

    [Fact]
    public void ComputeProyeccion_CalculatesExpectedYearEndAndIndices()
    {
        var corte = new DateOnly(2026, 11, 17);
        var res = _proj.ComputeProyeccion(
            pim: 1_000_000m, devengado: 700_000m, devengadoMensual: 150_000m,
            fisicoReal: 88.0m, ritmoSemanal: 2.5m, fechaCorte: corte, anioFiscal: 2026);

        Assert.True(res.DevengadoProyectadoFinAnio > 900_000m);
        Assert.Equal(100.0m, res.FisicoProyectadoFinAnio);
        Assert.True(res.LlegaAMeta);
        Assert.NotNull(res.FechaTerminoProyectada);
        Assert.Equal(1.10m, _proj.ComputeCpi(88m, 80m));
        Assert.Equal(0.88m, _proj.ComputeSpi(88m, 100m));
        Assert.True(_proj.IsAtrasado(60m, 75m));
        Assert.False(_proj.IsAtrasado(66m, 75m));
    }

    [Fact]
    public void ProgressReconciliation_EmitsA18OnlyWhenAboveThreshold()
    {
        var ok = _recon.Evaluate(70.0m, 75.0m, 5.0m);
        Assert.False(ok.SuperaUmbral);
        Assert.Equal("SIN_DISCREPANCIA", ok.EstadoConciliacionCodigo);

        var disc = _recon.Evaluate(70.0m, 75.1m, 5.0m);
        Assert.True(disc.SuperaUmbral);
        Assert.True(disc.DebeEmitirAlertaA18);
        Assert.Equal("PENDIENTE", disc.EstadoConciliacionCodigo);
        Assert.Equal(5.1m, disc.DiferenciaAbs);
    }

    [Fact]
    public void SecurityAndValueObjects_ValidateStrictRules()
    {
        Assert.True(Cui.TryCreate("9100101", out var cui));
        Assert.Equal("9100101", cui.Value);
        Assert.Throws<DomainRuleException>(() => new Cui("123"));
        Assert.Throws<DomainRuleException>(() => new Porcentaje(105m));

        Assert.Equal("DISENO TECNICO", MasterTextNormalizer.ToUpperAsciiSpanish("Diseño Técnico"));

        var hash = VerificationCodeGenerator.ComputeSha256Hex("test");
        var code = VerificationCodeGenerator.GenerateCode("AME", hash);
        Assert.StartsWith("PNSR-AME-", code);
        Assert.Equal(17, code.Length);

        var validator = new PasswordPolicyValidator();
        var pol = new PoliticaContrasena { LongitudMinima = 10, RequiereMayuscula = true, RequiereNumero = true, RequiereSimbolo = true };
        Assert.NotEmpty(validator.Validate("weak", pol));
        Assert.Empty(validator.Validate("Pnsr#2026Ok", pol));
    }
}
