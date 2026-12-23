namespace MentorMenteePlatform.Application.Common;

/// <summary>Trim and lowercase user emails so reads and writes use the same canonical form.</summary>
public static class EmailNormalizer
{
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}