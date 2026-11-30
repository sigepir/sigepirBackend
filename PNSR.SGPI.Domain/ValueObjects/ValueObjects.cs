using System.Text.RegularExpressions;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Domain.ValueObjects;

/// <summary>
/// Código Único de Inversión (7 dígitos numéricos).
/// </summary>
public readonly partial record struct Cui
{
    [GeneratedRegex(@"^\d{7}$")]
    private static partial Regex CuiRegex();

    public string Value { get; }

    public Cui(string value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (!CuiRegex().IsMatch(trimmed))
            throw new DomainRuleException("CUI_INVALIDO", $"El CUI '{value}' debe tener exactamente 7 dígitos numéricos.");
        Value = trimmed;
    }

    public static bool TryCreate(string? value, out Cui cui)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (CuiRegex().IsMatch(trimmed))
        {
            cui = new Cui(trimmed);
            return true;
        }
        cui = default;
        return false;
    }

    public override string ToString() => Value;
    public static implicit operator string(Cui cui) => cui.Value;
}

/// <summary>
/// Porcentaje acotado entre 0 y 100.
/// </summary>
public readonly record struct Porcentaje
{
    public decimal Value { get; }

    public Porcentaje(decimal value)
    {
        if (value < 0m || value > 100m)
            throw new DomainRuleException("PORCENTAJE_INVALIDO", $"El porcentaje {value} debe estar entre 0 y 100.");
        Value = decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    public override string ToString() => $"{Value:0.##}%";
    public static implicit operator decimal(Porcentaje p) => p.Value;
}
