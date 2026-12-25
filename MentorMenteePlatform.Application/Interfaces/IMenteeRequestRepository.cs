using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMenteeRequestRepository
{
    Task<int> CountPendingForMentorAsync(int mentorUserId);

    Task<IReadOnlyList<MenteeRequest>> GetPendingForMentorAsync(int mentorUserId);

    Task<MenteeRequest?> GetByIdForMentorAsync(int requestId, int mentorUserId);

    Task UpdateAsync(MenteeRequest request);
}
