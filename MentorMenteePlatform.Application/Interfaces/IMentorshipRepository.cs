using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorshipRepository
{
    Task<Mentorship?> GetLatestActiveForMenteeAsync(int menteeUserId);

    Task<int> CountUpcomingSessionsForMenteeAsync(int menteeUserId, DateTime utcNow);

    Task<IReadOnlyList<MentorshipSession>> GetUpcomingSessionsForMenteeAsync(
        int menteeUserId,
        DateTime utcNow);

    Task<int> CountActiveMentorshipsForMentorAsync(int mentorUserId);

    Task<IReadOnlyList<Mentorship>> GetActiveMentorshipsForMentorAsync(int mentorUserId);

    Task<int> CountSessionsInRangeForMentorAsync(
        int mentorUserId,
        DateTime rangeStartUtc,
        DateTime rangeEndExclusiveUtc);

    Task<IReadOnlyList<MentorshipSession>> GetUpcomingSessionsForMentorAsync(
        int mentorUserId,
        DateTime utcNow,
        int take);

    Task<IReadOnlyList<MentorshipSession>> GetPastSessionsWithoutFeedbackForMentorAsync(
        int mentorUserId,
        DateTime utcNow);

    Task<Mentorship?> GetActiveMentorshipAsync(int mentorUserId, int menteeUserId);

    Task<Mentorship> CreateMentorshipAsync(Mentorship mentorship, bool saveChanges = true);

    Task SaveChangesAsync();
}
