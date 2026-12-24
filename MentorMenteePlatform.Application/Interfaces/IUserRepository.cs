using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);

    Task<bool> ExistsByEmailAsync(string email);

    Task<User> CreateWithRoleAsync(
        User user,
        int roleId,
        IReadOnlyList<MentorCertificate>? certificates = null);
}
