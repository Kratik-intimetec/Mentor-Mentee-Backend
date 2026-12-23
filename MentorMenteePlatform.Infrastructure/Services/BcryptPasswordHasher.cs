using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Infrastructure.Services;

public class BcryptPasswordHasher : IPasswordHasher
{
    private static readonly string TimingSafeDummyHashValue =
        BCrypt.Net.BCrypt.HashPassword("MentorMenteePlatform.TimingSafeDummyPassword");

    public string TimingSafeDummyHash => TimingSafeDummyHashValue;

    public bool Verify(string password, string passwordHash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch
        {
            return false;
        }
    }

    public string Hash(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }
}
