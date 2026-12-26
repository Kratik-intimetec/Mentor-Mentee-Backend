using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMenteeDashboardService
{
    Task<MenteeDashboardSummaryDto> GetSummaryAsync(int menteeUserId);

    Task<IReadOnlyList<RecommendedMentorDto>> GetRecommendedMentorsAsync(int menteeUserId);

    Task<IReadOnlyList<UpcomingSessionDto>> GetUpcomingSessionsAsync(int menteeUserId);
}
