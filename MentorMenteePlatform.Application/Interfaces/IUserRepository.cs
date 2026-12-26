using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);

    Task<User?> GetByIdAsync(int userId);

    Task<User?> GetByIdWithCertificatesAsync(int userId);

    Task<bool> ExistsByEmailAsync(string email);

    Task<User> CreateWithRoleAsync(
        User user,
        int roleId,
        IReadOnlyList<MentorCertificate>? certificates = null);

    Task UpdateAsync(User user);

    Task UpdateMentorSkillsAsync(
        User user,
        IReadOnlyList<MentorCertificate> certificatesToRemove);

    Task DeleteUserGraphAsync(int userId);

    Task<IReadOnlyList<User>> GetExpiredIncompleteMentorsAsync(
        DateTime createdBeforeUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> GetActiveMentorsAsync(string mentorRoleName);
}
