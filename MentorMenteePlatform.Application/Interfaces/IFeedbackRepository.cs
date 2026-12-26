using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IFeedbackRepository
{
    Task<IReadOnlyList<Feedback>> GetReceivedByUserAsync(int toUserId);

    /// <summary>
    /// Averages of star ratings for feedback received by each mentor (ToUserId).
    /// Mentors with no rows are omitted from the dictionary.
    /// </summary>
    Task<IReadOnlyDictionary<int, decimal>> GetReceivedRatingAveragesAsync(
        IReadOnlyCollection<int> mentorUserIds);

    Task<IReadOnlyList<(int SessionId, int ToUserId)>> GetSubmittedPairsByFromUserAsync(int fromUserId);

    Task<bool> ExistsAsync(int sessionId, int fromUserId, int toUserId);

    Task AddAsync(Feedback feedback, bool saveChanges = true);
}
