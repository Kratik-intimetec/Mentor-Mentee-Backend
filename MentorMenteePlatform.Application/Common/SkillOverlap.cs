namespace MentorMenteePlatform.Application.Common;

public static class SkillOverlap
{
    public static IReadOnlyList<string> ParseSkillNames(string skillsCsv) =>
        skillsCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(SkillNameNormalizer.Normalize)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();

    public static bool SharesAnySkill(string leftCsv, string rightCsv) =>
        CountMatchingSkills(leftCsv, rightCsv) > 0;

    public static int CountMatchingSkills(string leftCsv, string rightCsv)
    {
        var left = ParseSkillNames(leftCsv)
            .Select(SkillNameNormalizer.NormalizationKey)
            .ToHashSet(StringComparer.Ordinal);
        if (left.Count == 0)
        {
            return 0;
        }

        return ParseSkillNames(rightCsv)
            .Select(SkillNameNormalizer.NormalizationKey)
            .Count(left.Contains);
    }

    public static string FormatFullName(string firstName, string lastName) =>
        $"{firstName} {lastName}".Trim();
}
