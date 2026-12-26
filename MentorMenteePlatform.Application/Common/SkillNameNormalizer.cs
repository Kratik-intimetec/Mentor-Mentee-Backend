namespace MentorMenteePlatform.Application.Common;

public static class SkillNameNormalizer
{
    public static string Normalize(string skillName) =>
        string.Join(' ', skillName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public static string NormalizationKey(string skillName) =>
        Normalize(skillName).ToLowerInvariant();
}
