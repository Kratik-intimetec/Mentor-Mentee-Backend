using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorshipRepository
{
    Task<Mentorship?> GetLatestActiveForMenteeAsync(int menteeUserId);

    Task<int> CountActiveMentorshipsForMentorAsync(int mentorUserId);

    Task<IReadOnlyList<Mentorship>> GetActiveMentorshipsForMentorAsync(int mentorUserId);

    Task<Mentorship?> GetActiveMentorshipAsync(int mentorUserId, int menteeUserId);

    Task<Mentorship> CreateMentorshipAsync(Mentorship mentorship, bool saveChanges = true);

    Task SaveChangesAsync();
}
