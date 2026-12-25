namespace MentorMenteePlatform.Application.Common;

public static class QuizSkillSelector
{
    public static IReadOnlyList<string> SelectSkillsForQuiz(
        IReadOnlyList<string> skillNames,
        int questionCount,
        int maxSkillNameLength,
        Random? random = null)
    {
        var cleaned = skillNames
            .Select(s => SkillNameNormalizer.Normalize(s))
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Length <= maxSkillNameLength ? s : s[..maxSkillNameLength])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (cleaned.Count == 0)
        {
            return [];
        }

        if (cleaned.Count > questionCount)
        {
            var rng = random ?? Random.Shared;
            cleaned = cleaned.OrderBy(_ => rng.Next()).Take(questionCount).ToList();
        }

        return DistributeEvenly(cleaned, questionCount);
    }

    private static IReadOnlyList<string> DistributeEvenly(IReadOnlyList<string> skills, int questionCount)
    {
        var result = new List<string>(questionCount);
        for (var i = 0; i < questionCount; i++)
        {
            result.Add(skills[i % skills.Count]);
        }

        return result;
    }

    public static IReadOnlyList<string> ParseSkillsCsv(string skillsCsv) =>
        skillsCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(SkillNameNormalizer.Normalize)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();
}
