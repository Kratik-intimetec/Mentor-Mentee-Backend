namespace MentorMenteePlatform.Application.Common;

public static class SessionTimeRange
{
    public static DateTime GetEndUtc(DateTime startTimeUtc, int durationMinutes) =>
        startTimeUtc.AddMinutes(durationMinutes);

    /// <summary>
    /// True when ranges overlap in time. Back-to-back (start equals other end) is not an overlap.
    /// </summary>
    public static bool Overlaps(
        DateTime startAUtc,
        int durationMinutesA,
        DateTime startBUtc,
        int durationMinutesB)
    {
        var endA = GetEndUtc(startAUtc, durationMinutesA);
        var endB = GetEndUtc(startBUtc, durationMinutesB);
        return startAUtc < endB && startBUtc < endA;
    }
}
