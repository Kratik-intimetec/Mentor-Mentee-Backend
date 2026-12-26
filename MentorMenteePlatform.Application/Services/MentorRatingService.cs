using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Application.Services;

public class MentorRatingService : IMentorRatingService
{
    public const int RatingDecimalPlaces = 1;

    private readonly IFeedbackRepository _feedbackRepository;
    private readonly IAppStrings _appStrings;

    public MentorRatingService(IFeedbackRepository feedbackRepository, IAppStrings appStrings)
    {
        _feedbackRepository = feedbackRepository;
        _appStrings = appStrings;
    }

    public async Task<decimal> GetAverageRatingAsync(int mentorUserId)
    {
        var ratings = await GetAverageRatingsAsync([mentorUserId]);
        return ratings[mentorUserId];
    }

    public async Task<IReadOnlyDictionary<int, decimal>> GetAverageRatingsAsync(
        IReadOnlyList<int> mentorUserIds)
    {
        var distinctIds = mentorUserIds.Distinct().ToList();
        if (distinctIds.Count == 0)
        {
            return new Dictionary<int, decimal>();
        }

        var rawAverages = await _feedbackRepository.GetReceivedRatingAveragesAsync(distinctIds);
        var defaultRating = (decimal)_appStrings.DefaultMentorStarRating;
        var result = new Dictionary<int, decimal>(distinctIds.Count);

        foreach (var mentorId in distinctIds)
        {
            result[mentorId] = rawAverages.TryGetValue(mentorId, out var average)
                ? RoundToOneDecimal(average)
                : RoundToOneDecimal(defaultRating);
        }

        return result;
    }

    public static decimal RoundToOneDecimal(decimal value) =>
        Math.Round(value, RatingDecimalPlaces, MidpointRounding.AwayFromZero);
}
