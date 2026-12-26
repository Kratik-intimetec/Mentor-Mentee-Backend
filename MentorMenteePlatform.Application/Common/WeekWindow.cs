namespace MentorMenteePlatform.Application.Common;

public static class WeekWindow
{
    /// <summary>
    /// Computes Monday 00:00 through Sunday end (exclusive next Monday) in the user's
    /// local offset, returned as UTC bounds.
    /// </summary>
    public static (DateTime WeekStartUtc, DateTime WeekEndExclusiveUtc) GetUtcBounds(
        DateTime utcNow,
        int timeZoneOffsetMinutes)
    {
        var offset = TimeSpan.FromMinutes(timeZoneOffsetMinutes);
        var localNow = utcNow + offset;
        var daysFromMonday = ((int)localNow.DayOfWeek + 6) % 7;
        var localMonday = localNow.Date.AddDays(-daysFromMonday);
        var localNextMonday = localMonday.AddDays(7);

        return (localMonday - offset, localNextMonday - offset);
    }
}
