using NUnit.Framework;

namespace MentorMenteePlatform.Test;

/// <summary>
/// Assembly-wide test setup. Extend when one-time expensive initialization is needed (e.g. large mapper configs).
/// </summary>
[SetUpFixture]
public class GlobalSetup
{
    [OneTimeSetUp]
    public void RunBeforeAnyTests()
    {
    }

    [OneTimeTearDown]
    public void RunAfterAllTests()
    {
    }
}
