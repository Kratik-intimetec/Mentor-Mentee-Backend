using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMenteeRequestRepository
{
    Task<int> CountPendingForMentorAsync(int mentorUserId);

    Task<IReadOnlyList<MenteeRequest>> GetPendingForMentorAsync(int mentorUserId);

    Task<IReadOnlyList<MenteeRequest>> GetPendingForMenteeAsync(int menteeUserId);

    Task<MenteeRequest?> GetPendingPairAsync(int menteeUserId, int mentorUserId);

    Task<MenteeRequest?> GetByIdForMentorAsync(int requestId, int mentorUserId);

    Task AddAsync(MenteeRequest request, bool saveChanges = true);

    Task UpdateAsync(MenteeRequest request, bool saveChanges = true);

    Task CancelPendingForMenteeExceptAsync(int menteeUserId, int exceptRequestId, bool saveChanges = true);

    Task SaveChangesAsync();
}
