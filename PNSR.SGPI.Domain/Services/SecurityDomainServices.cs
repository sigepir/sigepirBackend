using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PNSR.SGPI.Domain.Entities.Sec;

namespace PNSR.SGPI.Domain.Services;

/// <summary>
/// Valida contraseñas según [Sec].[PoliticasContrasena] asignada al rol del usuario.
/// </summary>
public sealed class PasswordPolicyValidator
{
    public IReadOnlyList<string> Validate(string password, PoliticaContrasena politica)
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(password) || password.Length < politica.LongitudMinima)
            errors.Add($"La contraseña debe tener al menos {politica.LongitudMinima} caracteres.");
        if (politica.RequiereMayuscula && !password.Any(char.IsUpper))
            errors.Add("La contraseña debe incluir al menos una letra mayúscula.");
        if (politica.RequiereNumero && !password.Any(char.IsDigit))
            errors.Add("La contraseña debe incluir al menos un número.");
        if (politica.RequiereSimbolo && !password.Any(ch => !char.IsLetterOrDigit(ch)))
            errors.Add("La contraseña debe incluir al menos un símbolo especial.");
        return errors;
    }
}

/// <summary>
/// Normaliza textos de tablas maestras a MAYÚSCULA sin tildes (LI-OTI.001 §3.6).
/// </summary>
public static class MasterTextNormalizer
{
    public static string ToUpperAsciiSpanish(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var decomposed = input.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(c);
            if (uc != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString()
            .Normalize(NormalizationForm.FormC)
            .Replace('ñ', 'n')
            .Replace('Ñ', 'N')
            .ToUpperInvariant();
    }
}

/// <summary>
/// Genera códigos verificables PNSR-XXX-HEX8 y hashes SHA-256 para documentos y exportaciones.
/// </summary>
public static class VerificationCodeGenerator
{
    public static string ComputeSha256Hex(ReadOnlySpan<byte> content)
        => Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    public static string ComputeSha256Hex(string text)
        => ComputeSha256Hex(Encoding.UTF8.GetBytes(text));

    public static string GenerateCode(string tipoExportacionCodigo, string hashSha256)
    {
        var prefix = (tipoExportacionCodigo ?? "DOC").Trim().ToUpperInvariant();
        if (prefix.Length > 3) prefix = prefix[..3];
        var hex8 = (hashSha256.Length >= 8 ? hashSha256[..8] : hashSha256.PadRight(8, '0')).ToUpperInvariant();
        return $"PNSR-{prefix}-{hex8}";
    }
}
