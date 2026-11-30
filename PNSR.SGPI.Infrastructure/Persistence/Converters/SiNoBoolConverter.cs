using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace PNSR.SGPI.Infrastructure.Persistence.Converters;

/// <summary>
/// Conversor global bool ↔ CHAR(1) ('S'/'N') conforme a MVCS LI-OTI.001 §3.7.
/// </summary>
public sealed class SiNoBoolConverter : ValueConverter<bool, string>
{
    public SiNoBoolConverter()
        : base(
            v => v ? "S" : "N",
            v => string.Equals(v, "S", StringComparison.OrdinalIgnoreCase))
    {
    }
}
