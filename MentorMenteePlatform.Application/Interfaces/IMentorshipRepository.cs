using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorshipRepository
{
    Task<Mentorship?> GetLatestActiveForMenteeAsync(int menteeUserId);

    Task<int> CountUpcomingSessionsForMenteeAsync(int menteeUserId, DateTime utcNow);

    Task<IReadOnlyList<MentorshipSession>> GetUpcomingSessionsForMenteeAsync(
        int menteeUserId,
        DateTime utcNow);
}
