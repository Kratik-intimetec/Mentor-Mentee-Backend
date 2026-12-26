namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorRatingService
{
    Task<decimal> GetAverageRatingAsync(int mentorUserId);

    Task<IReadOnlyDictionary<int, decimal>> GetAverageRatingsAsync(IReadOnlyList<int> mentorUserIds);
}
