using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Persistence;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class ParameterCacheService(
    ApplicationDbContext db,
    IMemoryCache memoryCache) : IParameterCache
{
    private const string CacheKey = "SSCPI_CFG_PARAMETROS_ALL";

    private async Task<Dictionary<string, string>> LoadAllAsync(CancellationToken ct)
    {
        if (memoryCache.TryGetValue(CacheKey, out Dictionary<string, string>? cached) && cached is not null)
            return cached;

        var rows = await db.Parametros
            .AsNoTracking()
            .Where(p => p.Activo)
            .Select(p => new { p.Clave, p.Valor })
            .ToListAsync(ct);

        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows) dict[r.Clave] = r.Valor;

        memoryCache.Set(CacheKey, dict, TimeSpan.FromMinutes(10));
        return dict;
    }

    public async Task<string> GetStringAsync(string clave, string defaultValue, CancellationToken ct = default)
    {
        var all = await LoadAllAsync(ct);
        return all.TryGetValue(clave, out var val) && !string.IsNullOrWhiteSpace(val) ? val : defaultValue;
    }

    public async Task<decimal> GetDecimalAsync(string clave, decimal defaultValue, CancellationToken ct = default)
    {
        var raw = await GetStringAsync(clave, string.Empty, ct);
        return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : defaultValue;
    }

    public async Task<int> GetIntAsync(string clave, int defaultValue, CancellationToken ct = default)
    {
        var raw = await GetStringAsync(clave, string.Empty, ct);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : defaultValue;
    }

    public async Task<DateOnly> GetDateAsync(string clave, DateOnly defaultValue, CancellationToken ct = default)
    {
        var raw = await GetStringAsync(clave, string.Empty, ct);
        return DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : defaultValue;
    }

    public void InvalidateAll() => memoryCache.Remove(CacheKey);
}

public static class ParameterCacheExtensions
{
    public static Task<DateOnly> GetFechaCorteAsync(
        this IParameterCache parameterCache,
        TimeProvider timeProvider,
        CancellationToken ct = default)
        => parameterCache.GetDateAsync(
            "sistema.fecha_corte",
            DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime),
            ct);
}
