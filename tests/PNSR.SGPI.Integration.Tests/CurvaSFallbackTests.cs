using PNSR.SGPI.Infrastructure.ExternalServices;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class CurvaSFallbackTests
{
    [Fact]
    public void ParseCurvaSFromSsiJson_WhenCurrentYearHasNoMonthlyRows_FallsBackToLatestYearWithMonthlyData()
    {
        // DEV2 tiene PIM en 2026 (anio vigente) y 2025, pero MES solo tiene filas de 2025
        const string dev2Json = """
        [
          { "NUM_ANIO": 2026, "MTO_PIM": 500000, "MTO_DEVEN": 0 },
          { "NUM_ANIO": 2025, "MTO_PIM": 1000000, "MTO_DEVEN": 750000 }
        ]
        """;
        const string mesJson = """
        [
          { "NUM_ANIO": 2025, "COD_MES": 1, "MTO_DEVEN": 250000, "MTO_PROG": 300000, "MTO_ACT": 0 },
          { "NUM_ANIO": 2025, "COD_MES": 2, "MTO_DEVEN": 500000, "MTO_PROG": 700000, "MTO_ACT": 0 }
        ]
        """;

        var points = CurvaSOficialAdapter.ParseCurvaSFromSsiJson(dev2Json, mesJson, new DateOnly(2026, 12, 30));

        Assert.Equal(2, points.Count);
        Assert.Equal(new DateOnly(2025, 1, 31), points[0].FechaPunto);
        Assert.Equal(25.00m, points[0].FinancieroPct);
        Assert.Equal(30.00m, points[0].ProgramadoPct);
        Assert.Equal(new DateOnly(2025, 2, 28), points[1].FechaPunto);
        Assert.Equal(75.00m, points[1].FinancieroPct);
        Assert.Equal(100.00m, points[1].ProgramadoPct);
    }

    [Fact]
    public void ParseCurvaSFromSsiJson_WhenCurrentYearHasMonthlyRows_UsesCurrentYear()
    {
        const string dev2Json = """
        [
          { "NUM_ANIO": 2026, "MTO_PIM": 200000, "MTO_DEVEN": 100000 },
          { "NUM_ANIO": 2025, "MTO_PIM": 1000000, "MTO_DEVEN": 900000 }
        ]
        """;
        const string mesJson = """
        [
          { "NUM_ANIO": 2025, "COD_MES": 12, "MTO_DEVEN": 900000, "MTO_PROG": 1000000, "MTO_ACT": 0 },
          { "NUM_ANIO": 2026, "COD_MES": 3, "MTO_DEVEN": 100000, "MTO_PROG": 200000, "MTO_ACT": 0 }
        ]
        """;

        var points = CurvaSOficialAdapter.ParseCurvaSFromSsiJson(dev2Json, mesJson, new DateOnly(2026, 12, 30));

        Assert.Single(points);
        Assert.Equal(new DateOnly(2026, 3, 31), points[0].FechaPunto);
        Assert.Equal(50.00m, points[0].FinancieroPct);
        Assert.Equal(100.00m, points[0].ProgramadoPct);
    }

    [Fact]
    public void ParseCurvaSFromSsiJson_WhenEmptyOrInvalid_ReturnsEmptyList()
    {
        Assert.Empty(CurvaSOficialAdapter.ParseCurvaSFromSsiJson(null, "[]", new DateOnly(2026, 12, 30)));
        Assert.Empty(CurvaSOficialAdapter.ParseCurvaSFromSsiJson("[]", null, new DateOnly(2026, 12, 30)));
    }
}
