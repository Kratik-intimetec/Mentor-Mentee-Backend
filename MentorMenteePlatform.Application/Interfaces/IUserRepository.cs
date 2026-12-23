using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
}
