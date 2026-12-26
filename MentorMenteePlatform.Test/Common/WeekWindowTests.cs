using MentorMenteePlatform.Application.Common;

namespace MentorMenteePlatform.Test.Common;

[TestFixture]
public class WeekWindowTests
{
    [Test]
    public void GetUtcBounds_IndiaOffset_WeekIsSevenDays()
    {
        // Wednesday 2026-12-23 12:00 UTC ≈ Wed evening IST (+330)
        var utcNow = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);
        var (start, end) = WeekWindow.GetUtcBounds(utcNow, 330);

        Assert.That(end - start, Is.EqualTo(TimeSpan.FromDays(7)));
        // Local Monday 2026-12-21 00:00 IST = 2026-12-20 18:30 UTC
        Assert.That(start, Is.EqualTo(new DateTime(2026, 12, 20, 18, 30, 0, DateTimeKind.Unspecified)));
    }

    [Test]
    public void GetUtcBounds_SundayLocal_StillUsesCurrentWeekMonday()
    {
        // Sunday 2026-12-27 10:00 UTC with +0 offset
        var utcNow = new DateTime(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc);
        var (start, end) = WeekWindow.GetUtcBounds(utcNow, 0);

        Assert.That(start.Date, Is.EqualTo(new DateTime(2026, 12, 21)));
        Assert.That(end.Date, Is.EqualTo(new DateTime(2026, 12, 28)));
    }
}
