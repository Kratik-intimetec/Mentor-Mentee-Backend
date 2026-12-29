using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMenteeSessionService
{
    Task<IReadOnlyList<MenteeSessionDto>> GetUpcomingSessionsAsync(int menteeUserId, int? take);
}
