using System.Globalization;
using System.Text.Json;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// Validador oficial de ventana de corte semanal (hora de Perú, America/Lima):
/// - Abre el lunes a las 08:00 a. m.
/// - Cierra el viernes a las 04:00 p. m. (16:00); si ese viernes es feriado nacional, cierra el día hábil anterior a las 04:00 p. m.
/// - Un corte cerrado nunca se reabre.
/// </summary>
public static class CorteSemanalValidator
{
    public static IReadOnlySet<DateOnly> ParseHolidays(string? json)
    {
        var set = new HashSet<DateOnly>();
        if (string.IsNullOrWhiteSpace(json)) return set;
        try
        {
            var items = JsonSerializer.Deserialize<string[]>(json);
            if (items is null) return set;
            foreach (var s in items)
            {
                if (DateOnly.TryParseExact(s?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                    set.Add(d);
            }
        }
        catch
        {
            // Ignorar JSON malformado en feriados
        }
        return set;
    }

    public static bool IsWeeklyWindowOpen(
        DateTimeOffset nowUtc,
        IReadOnlySet<DateOnly> holidays,
        out string reason,
        out DateOnly corteFriday)
    {
        var peruZone = ResolvePeruTimeZone();
        var localNow = TimeZoneInfo.ConvertTime(nowUtc, peruZone);
        var today = DateOnly.FromDateTime(localNow.DateTime);

        // Calcular lunes de la semana actual (lunes = 0 .. domingo = 6)
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        var monday = today.AddDays(-daysSinceMonday);
        corteFriday = monday.AddDays(4);

        // Si el viernes es feriado, retroceder al día hábil anterior
        var closeDate = corteFriday;
        while (holidays.Contains(closeDate) || closeDate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            closeDate = closeDate.AddDays(-1);
            if (closeDate < monday) break;
        }

        var openAt = monday.ToDateTime(new TimeOnly(8, 0));
        var closeAt = closeDate.ToDateTime(new TimeOnly(16, 0));
        var nowLocalDt = localNow.DateTime;

        if (nowLocalDt < openAt)
        {
            reason = $"La ventana de registro semanal abre el lunes {monday:dd/MM/yyyy} a las 08:00 a. m. (hora Perú).";
            return false;
        }

        if (nowLocalDt >= closeAt)
        {
            reason = $"El corte semanal cerró el {closeDate:dd/MM/yyyy} a las 04:00 p. m. (hora Perú). Un corte cerrado no se reabre; el próximo registro abre el lunes {monday.AddDays(7):dd/MM/yyyy} a las 08:00 a. m.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    private static TimeZoneInfo ResolvePeruTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Lima"); }
        catch
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"); }
            catch { return TimeZoneInfo.CreateCustomTimeZone("Peru", TimeSpan.FromHours(-5), "Peru", "Peru"); }
        }
    }
}
