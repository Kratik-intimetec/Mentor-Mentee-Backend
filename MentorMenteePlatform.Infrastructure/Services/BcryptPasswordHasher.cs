using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Infrastructure.Services;

public class BcryptPasswordHasher : IPasswordHasher
{
    public bool Verify(string password, string passwordHash)
    {
        return BCrypt.Net.BCrypt.Verify(password, passwordHash);
    }

    public string Hash(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }
}