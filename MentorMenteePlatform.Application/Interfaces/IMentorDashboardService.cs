using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorDashboardService
{
    Task<MentorDashboardSummaryDto> GetSummaryAsync(int mentorUserId, int timeZoneOffsetMinutes);

    Task<IReadOnlyList<MentorUpcomingSessionDto>> GetUpcomingSessionsAsync(int mentorUserId);

    Task<IReadOnlyList<MentorMenteeRequestDto>> GetMenteeRequestsAsync(int mentorUserId);

    Task<IReadOnlyList<MentorMenteeDto>> GetMenteesAsync(int mentorUserId);

    Task AcceptMenteeRequestAsync(int mentorUserId, int requestId);

    Task RejectMenteeRequestAsync(int mentorUserId, int requestId);

    Task<IReadOnlyList<MentorPendingFeedbackDto>> GetPendingFeedbackAsync(int mentorUserId);
}
