using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IFeedbackHistoryService
{
    Task<IReadOnlyList<FeedbackHistoryDto>> GetHistoryAsync(int userId);

    Task<IReadOnlyList<PendingFeedbackDto>> GetPendingForMentorAsync(int mentorUserId);

    Task<IReadOnlyList<PendingFeedbackDto>> GetPendingForMenteeAsync(int menteeUserId);

    Task SubmitMentorFeedbackAsync(
        int mentorUserId,
        int sessionId,
        SubmitMentorFeedbackRequestDto request);

    Task SubmitMenteeFeedbackAsync(
        int menteeUserId,
        int sessionId,
        SubmitMenteeFeedbackRequestDto request);
}
