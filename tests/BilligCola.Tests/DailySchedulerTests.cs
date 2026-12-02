using BilligCola.Scheduling;

namespace BilligCola.Tests;

public class DailySchedulerTests
{
    private static readonly TimeZoneInfo Copenhagen = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
    private static readonly TimeOnly Noon = new(12, 0);

    [Fact]
    public void Runs_later_today_when_time_has_not_passed()
    {
        // 10:00 local (CET, UTC+1) -> 12:00 local today = 11:00 UTC.
        var next = DailyScheduler.NextRun(new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero), Noon, Copenhagen);
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 11, 0, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void Runs_tomorrow_when_time_has_passed_or_is_now()
    {
        var next = DailyScheduler.NextRun(new(2026, 12, 2, 11, 0, 0, TimeSpan.Zero), Noon, Copenhagen);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 11, 0, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void Uses_summer_time_offset()
    {
        // CEST is UTC+2, so 12:00 local = 10:00 UTC.
        var next = DailyScheduler.NextRun(new(2027, 7, 1, 5, 0, 0, TimeSpan.Zero), Noon, Copenhagen);
        Assert.Equal(new DateTimeOffset(2027, 7, 1, 10, 0, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void Crosses_spring_forward_correctly()
    {
        // 2027-03-28: clocks go 02:00 -> 03:00. Noon on the 27th is CET, on the 28th CEST.
        var afterNoon27 = new DateTimeOffset(2027, 3, 27, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2027, 3, 28, 10, 0, 0, TimeSpan.Zero), DailyScheduler.NextRun(afterNoon27, Noon, Copenhagen));
    }

    [Fact]
    public void Time_in_spring_forward_gap_runs_an_hour_later()
    {
        var next = DailyScheduler.NextRun(new(2027, 3, 27, 12, 0, 0, TimeSpan.Zero), new TimeOnly(2, 30), Copenhagen);
        // 02:30 does not exist on 2027-03-28; run at 03:30 CEST = 01:30 UTC.
        Assert.Equal(new DateTimeOffset(2027, 3, 28, 1, 30, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void Repeated_time_at_fall_back_runs_once_at_first_occurrence()
    {
        // 2027-10-31: clocks go 03:00 CEST -> 02:00 CET, so 02:30 happens twice.
        var first = DailyScheduler.NextRun(new(2027, 10, 30, 12, 0, 0, TimeSpan.Zero), new TimeOnly(2, 30), Copenhagen);
        Assert.Equal(new DateTimeOffset(2027, 10, 31, 0, 30, 0, TimeSpan.Zero), first);

        var second = DailyScheduler.NextRun(first, new TimeOnly(2, 30), Copenhagen);
        Assert.Equal(new DateTimeOffset(2027, 11, 1, 1, 30, 0, TimeSpan.Zero), second);
    }
}
