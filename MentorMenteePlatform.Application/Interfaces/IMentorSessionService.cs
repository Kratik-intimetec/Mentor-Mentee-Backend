using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorSessionService
{
    Task<MentorSessionDto> CreateSessionAsync(int mentorUserId, CreateMentorSessionRequestDto request);

    Task<MentorSessionDto> GetSessionAsync(int mentorUserId, int sessionId);

    Task<MentorSessionDto> RescheduleSessionAsync(
        int mentorUserId,
        int sessionId,
        RescheduleMentorSessionRequestDto request);

    Task<IReadOnlyList<MentorSessionDto>> GetUpcomingSessionsAsync(int mentorUserId);
}
