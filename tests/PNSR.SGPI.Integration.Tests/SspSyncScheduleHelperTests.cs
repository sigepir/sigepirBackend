using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Services;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class SspSyncScheduleHelperTests
{
    private static readonly SspOptions DefaultPeruOptions = new()
    {
        SyncTimeZoneId = "America/Lima",
        SyncScheduleTimes = ["06:00", "13:20"],
        AllowGeovisorBypassCache = false
    };

    [Fact]
    public void Before0600Peru_SchedulesSameDayAt0600()
    {
        // 05:30 Peru (UTC-5) = 10:30 UTC
        var nowUtc = new DateTimeOffset(2026, 12, 21, 10, 30, 0, TimeSpan.Zero);

        var nextUtc = SspSyncScheduleHelper.GetNextScheduledRunUtc(nowUtc, DefaultPeruOptions);

        // Expected: 06:00 Peru = 11:00 UTC same day
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 11, 0, 0, TimeSpan.Zero), nextUtc);
    }

    [Fact]
    public void Between0600And1320Peru_SchedulesSameDayAt1320()
    {
        // 06:01 Peru (UTC-5) = 11:01 UTC
        var nowUtc = new DateTimeOffset(2026, 12, 21, 11, 1, 0, TimeSpan.Zero);

        var nextUtc = SspSyncScheduleHelper.GetNextScheduledRunUtc(nowUtc, DefaultPeruOptions);

        // Expected: 13:20 Peru = 18:20 UTC same day
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 18, 20, 0, TimeSpan.Zero), nextUtc);
    }

    [Fact]
    public void After1320Peru_SchedulesNextDayAt0600()
    {
        // 13:21 Peru (UTC-5) = 18:21 UTC
        var nowUtc = new DateTimeOffset(2026, 12, 21, 18, 21, 0, TimeSpan.Zero);

        var nextUtc = SspSyncScheduleHelper.GetNextScheduledRunUtc(nowUtc, DefaultPeruOptions);

        // Expected: 06:00 Peru next day = 11:00 UTC on 2026-12-22
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 11, 0, 0, TimeSpan.Zero), nextUtc);
    }

    [Fact]
    public void ExactScheduledMinute_AdvancesToFollowingWindow()
    {
        // Exact 06:00:00 Peru = 11:00:00 UTC -> must advance to 13:20 same day (never tight-loop)
        var nowUtc = new DateTimeOffset(2026, 12, 21, 11, 0, 0, TimeSpan.Zero);

        var nextUtc = SspSyncScheduleHelper.GetNextScheduledRunUtc(nowUtc, DefaultPeruOptions);

        Assert.Equal(new DateTimeOffset(2026, 12, 21, 18, 20, 0, TimeSpan.Zero), nextUtc);
    }

    [Fact]
    public void EmptyOrInvalidSchedule_FallsBackTo0600And1320()
    {
        var opts = new SspOptions
        {
            SyncTimeZoneId = "America/Lima",
            SyncScheduleTimes = ["invalid", ""]
        };

        var parsed = SspSyncScheduleHelper.ParseScheduleTimes(opts.SyncScheduleTimes);

        Assert.Equal([new TimeOnly(6, 0), new TimeOnly(13, 20)], parsed);
    }
}
