using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using Moq;

namespace MentorMenteePlatform.Test.Common;

[TestFixture]
public class MentorRatingServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IFeedbackRepository> _feedbacks = null!;
    private MentorRatingService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _feedbacks = new Mock<IFeedbackRepository>();
        _service = new MentorRatingService(_feedbacks.Object, _appStrings);
    }

    [Test]
    public async Task GetAverageRating_NoFeedback_ReturnsDefault()
    {
        _feedbacks
            .Setup(x => x.GetReceivedRatingAveragesAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal>());

        var rating = await _service.GetAverageRatingAsync(5);

        Assert.That(rating, Is.EqualTo(3.0m));
    }

    [Test]
    public async Task GetAverageRating_OneRating_ReturnsThatValue()
    {
        _feedbacks
            .Setup(x => x.GetReceivedRatingAveragesAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [5] = 4m });

        var rating = await _service.GetAverageRatingAsync(5);

        Assert.That(rating, Is.EqualTo(4.0m));
    }

    [Test]
    public async Task GetAverageRating_ManyRatings_AveragesAndRoundsToOneDecimal()
    {
        // Raw average of 4 and 5 is 4.5; of 1,2,2 is ~1.666 → 1.7
        _feedbacks
            .Setup(x => x.GetReceivedRatingAveragesAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal>
            {
                [5] = 4.5m,
                [6] = 1.6666666667m
            });

        var ratings = await _service.GetAverageRatingsAsync([5, 6]);

        Assert.That(ratings[5], Is.EqualTo(4.5m));
        Assert.That(ratings[6], Is.EqualTo(1.7m));
    }

    [Test]
    public async Task GetAverageRatings_OnlyIncludesRequestedMentors_DefaultsMissing()
    {
        _feedbacks
            .Setup(x => x.GetReceivedRatingAveragesAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [5] = 5m, [99] = 1m });

        var ratings = await _service.GetAverageRatingsAsync([5, 7]);

        Assert.That(ratings[5], Is.EqualTo(5.0m));
        Assert.That(ratings[7], Is.EqualTo(3.0m));
        Assert.That(ratings.ContainsKey(99), Is.False);
    }

    [Test]
    public void RoundToOneDecimal_UsesAwayFromZero()
    {
        Assert.That(MentorRatingService.RoundToOneDecimal(2.25m), Is.EqualTo(2.3m));
        Assert.That(MentorRatingService.RoundToOneDecimal(2.24m), Is.EqualTo(2.2m));
    }
}
