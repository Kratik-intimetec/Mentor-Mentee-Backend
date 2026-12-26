using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Common;

public static class MenteeSkillSelection
{
    public static async Task<IReadOnlyList<MenteeSkill>> ResolveAsync(
        IReadOnlyList<int> skillIds,
        IMenteeSkillRepository menteeSkillRepository,
        IAppStrings appStrings)
    {
        var distinctIds = skillIds.Distinct().ToList();

        if (distinctIds.Count < appStrings.MinMenteeSkills)
        {
            throw new AppValidationException(appStrings.MenteeSkillsRequired);
        }

        if (distinctIds.Count > appStrings.MaxMenteeSkills)
        {
            throw new AppValidationException(appStrings.MenteeSkillsTooMany);
        }

        if (distinctIds.Count != skillIds.Count)
        {
            throw new AppValidationException(appStrings.DuplicateSkillIds);
        }

        var skills = await menteeSkillRepository.GetByIdsAsync(distinctIds);
        if (skills.Count != distinctIds.Count)
        {
            throw new AppValidationException(appStrings.UnknownSkillIds);
        }

        return skills;
    }

    public static string ToCsv(IEnumerable<MenteeSkill> skills) =>
        string.Join(", ", skills.Select(s => s.Name));
}
