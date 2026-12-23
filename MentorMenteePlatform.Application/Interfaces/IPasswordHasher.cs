namespace MentorMenteePlatform.Application.Interfaces;

public interface IPasswordHasher
{
    /// <summary>Valid bcrypt hash used when no user exists so verification timing does not reveal account presence.</summary>
    string TimingSafeDummyHash { get; }

    bool Verify(string password, string passwordHash);
    string Hash(string password);
}
