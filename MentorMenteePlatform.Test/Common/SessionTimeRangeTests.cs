using MentorMenteePlatform.Application.Common;

namespace MentorMenteePlatform.Test.Common;

[TestFixture]
public class SessionTimeRangeTests
{
    [Test]
    public void Overlaps_FullOverlap_IsTrue()
    {
        var start = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        Assert.That(SessionTimeRange.Overlaps(start, 60, start, 60), Is.True);
    }

    [Test]
    public void Overlaps_PartialOverlap_IsTrue()
    {
        var a = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var b = new DateTime(2026, 1, 1, 10, 30, 0, DateTimeKind.Utc);
        Assert.That(SessionTimeRange.Overlaps(a, 60, b, 60), Is.True);
    }

    [Test]
    public void Overlaps_Contained_IsTrue()
    {
        var outer = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var inner = new DateTime(2026, 1, 1, 10, 15, 0, DateTimeKind.Utc);
        Assert.That(SessionTimeRange.Overlaps(outer, 60, inner, 15), Is.True);
    }

    [Test]
    public void Overlaps_BackToBack_IsFalse()
    {
        var first = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var second = new DateTime(2026, 1, 1, 10, 30, 0, DateTimeKind.Utc);
        Assert.That(SessionTimeRange.Overlaps(first, 30, second, 30), Is.False);
        Assert.That(SessionTimeRange.Overlaps(second, 30, first, 30), Is.False);
    }
}
