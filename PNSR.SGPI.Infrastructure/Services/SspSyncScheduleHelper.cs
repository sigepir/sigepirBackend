using System.Globalization;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// Calcula las ventanas diarias exactas de consulta a la API SSP-MVCS (por defecto 06:00 y 13:20 hora Perú)
/// de forma determinista y compatible con Windows ("SA Pacific Standard Time") y Linux ("America/Lima").
/// </summary>
public static class SspSyncScheduleHelper
{
    private static readonly TimeOnly[] DefaultSchedule = [new TimeOnly(6, 0), new TimeOnly(13, 20)];

    public static TimeZoneInfo ResolvePeruTimeZone(string? preferredId = null)
    {
        var candidates = new[] { preferredId, "America/Lima", "SA Pacific Standard Time" };
        foreach (var id in candidates)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id.Trim());
            }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.CreateCustomTimeZone("Peru-UTC-5", TimeSpan.FromHours(-5), "Peru Standard Time", "Peru Standard Time");
    }

    public static IReadOnlyList<TimeOnly> ParseScheduleTimes(IEnumerable<string>? rawTimes)
    {
        if (rawTimes is null) return DefaultSchedule;

        var parsed = new List<TimeOnly>();
        foreach (var raw in rawTimes)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            if (TimeOnly.TryParseExact(raw.Trim(), ["HH:mm", "H:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            {
                parsed.Add(t);
            }
        }

        return parsed.Count > 0
            ? parsed.Distinct().OrderBy(t => t).ToArray()
            : DefaultSchedule;
    }

    /// <summary>
    /// Retorna el instante UTC del próximo horario programado estrictamente posterior a <paramref name="nowUtc"/>.
    /// </summary>
    public static DateTimeOffset GetNextScheduledRunUtc(DateTimeOffset nowUtc, SspOptions options)
        => GetNextScheduledRunUtc(nowUtc, ParseScheduleTimes(options.SyncScheduleTimes), ResolvePeruTimeZone(options.SyncTimeZoneId));

    public static DateTimeOffset GetNextScheduledRunUtc(
        DateTimeOffset nowUtc,
        IReadOnlyList<TimeOnly> scheduleTimes,
        TimeZoneInfo tz)
    {
        var ordered = scheduleTimes.Count > 0 ? scheduleTimes : DefaultSchedule;
        var localNow = TimeZoneInfo.ConvertTime(nowUtc, tz);
        var today = DateOnly.FromDateTime(localNow.DateTime);

        foreach (var slot in ordered)
        {
            var candidateLocal = today.ToDateTime(slot, DateTimeKind.Unspecified);
            var candidateUtc = new DateTimeOffset(candidateLocal, tz.GetUtcOffset(candidateLocal)).ToUniversalTime();
            if (candidateUtc > nowUtc)
                return candidateUtc;
        }

        var tomorrow = today.AddDays(1);
        var firstTomorrowLocal = tomorrow.ToDateTime(ordered[0], DateTimeKind.Unspecified);
        return new DateTimeOffset(firstTomorrowLocal, tz.GetUtcOffset(firstTomorrowLocal)).ToUniversalTime();
    }

    /// <summary>
    /// Formatea los horarios programados en formato legible 12 h (ej.: "06:00 a. m. y 01:20 p. m.").
    /// </summary>
    public static string FormatScheduleSummary(SspOptions options)
    {
        var slots = ParseScheduleTimes(options.SyncScheduleTimes);
        var labels = slots.Select(t =>
        {
            var h = t.Hour % 12;
            if (h == 0) h = 12;
            var ampm = t.Hour < 12 ? "a. m." : "p. m.";
            return $"{h:00}:{t.Minute:00} {ampm}";
        }).ToArray();

        return labels.Length switch
        {
            0 => "06:00 a. m. y 01:20 p. m.",
            1 => labels[0],
            _ => string.Join(", ", labels[..^1]) + " y " + labels[^1]
        };
    }
}
