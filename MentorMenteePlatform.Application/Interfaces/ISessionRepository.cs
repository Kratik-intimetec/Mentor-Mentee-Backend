using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface ISessionRepository
{
    Task<IReadOnlyList<Session>> GetMentorSessionsOverlappingAsync(
        int mentorId,
        DateTime startTimeUtc,
        DateTime endTimeUtc);

    Task<IReadOnlyList<Session>> GetMentorSessionsOverlappingExcludingAsync(
        int mentorId,
        DateTime startTimeUtc,
        DateTime endTimeUtc,
        int excludeSessionId);

    Task<Session?> GetByIdForMentorAsync(int sessionId, int mentorId);

    Task<Session?> GetTrackedByIdForMentorAsync(int sessionId, int mentorId);

    Task<IReadOnlyList<Session>> GetUpcomingForMentorAsync(int mentorId, DateTime utcNow);

    Task<IReadOnlyList<Session>> GetUpcomingForMenteeAsync(
        int menteeId,
        DateTime utcNow,
        int? take);

    Task<IReadOnlyList<Session>> GetEndedForMentorAsync(int mentorId, DateTime utcNow);

    Task<IReadOnlyList<Session>> GetEndedForMenteeAsync(int menteeId, DateTime utcNow);

    Task<Session?> GetByIdWithParticipantsAsync(int sessionId);

    Task<int> CountForMentorInRangeAsync(
        int mentorId,
        DateTime rangeStartUtc,
        DateTime rangeEndExclusiveUtc);

    Task<Session> AddAsync(Session session, bool saveChanges = true);

    Task SaveChangesAsync();

    Task ExecuteInSerializableTransactionAsync(Func<Task> action);
}
