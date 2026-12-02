namespace BilligCola.Scheduling;

public static class DailyScheduler
{
    /// <summary>
    /// The next instant (UTC) strictly after <paramref name="now"/> at which the local time in
    /// <paramref name="timeZone"/> is <paramref name="timeOfDay"/>. A time skipped by a daylight-saving
    /// jump runs an hour later; a repeated time runs at its first occurrence.
    /// </summary>
    public static DateTimeOffset NextRun(DateTimeOffset now, TimeOnly timeOfDay, TimeZoneInfo timeZone)
    {
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);

        for (var day = 0; ; day++)
        {
            var local = localToday.AddDays(day).ToDateTime(timeOfDay, DateTimeKind.Unspecified);
            if (timeZone.IsInvalidTime(local))
                local = local.AddHours(1);

            // For an ambiguous time take the larger (daylight) offset, i.e. the first occurrence.
            var offset = timeZone.IsAmbiguousTime(local)
                ? timeZone.GetAmbiguousTimeOffsets(local).Max()
                : timeZone.GetUtcOffset(local);

            var candidate = new DateTimeOffset(local, offset).ToUniversalTime();
            if (candidate > now)
                return candidate;
        }
    }
}
