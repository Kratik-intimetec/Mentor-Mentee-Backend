using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Application.Services;

public class MenteeProfileService : IMenteeProfileService
{
    private readonly IUserRepository _userRepository;
    private readonly IMenteeSkillRepository _menteeSkillRepository;
    private readonly IAppStrings _appStrings;

    public MenteeProfileService(
        IUserRepository userRepository,
        IMenteeSkillRepository menteeSkillRepository,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _menteeSkillRepository = menteeSkillRepository;
        _appStrings = appStrings;
    }

    public async Task<MenteeProfileDto> GetProfileAsync(int menteeUserId)
    {
        var mentee = await RequireMenteeAsync(menteeUserId);
        return await MapProfileAsync(mentee);
    }

    public async Task<MenteeProfileDto> UpdateSkillsAsync(
        int menteeUserId,
        UpdateMenteeSkillsRequestDto request)
    {
        var mentee = await RequireMenteeAsync(menteeUserId);
        var selectedSkills = await MenteeSkillSelection.ResolveAsync(
            request.SkillIds,
            _menteeSkillRepository,
            _appStrings);

        mentee.Skills = MenteeSkillSelection.ToCsv(selectedSkills);
        await _userRepository.UpdateAsync(mentee);

        return await MapProfileAsync(mentee);
    }

    private async Task<MenteeProfileDto> MapProfileAsync(Domain.Entities.User mentee)
    {
        var catalog = await _menteeSkillRepository.GetAllAsync();
        var selectedNames = SkillOverlap.ParseSkillNames(mentee.Skills)
            .Select(SkillNameNormalizer.NormalizationKey)
            .ToHashSet(StringComparer.Ordinal);

        var skills = catalog
            .Where(skill => selectedNames.Contains(SkillNameNormalizer.NormalizationKey(skill.Name)))
            .Select(skill => new SkillDto { Id = skill.Id, Name = skill.Name })
            .ToList();

        return new MenteeProfileDto
        {
            UserId = mentee.Id,
            Name = SkillOverlap.FormatFullName(mentee.FirstName, mentee.LastName),
            Email = mentee.Email,
            ContactNumber = mentee.ContactNumber,
            Skills = skills
        };
    }

    private async Task<Domain.Entities.User> RequireMenteeAsync(int menteeUserId)
    {
        var user = await _userRepository.GetByIdAsync(menteeUserId)
            ?? throw new AppValidationException(_appStrings.MenteeNotFound);

        var roleName = user.UserRoles.FirstOrDefault()?.Role.Name ?? string.Empty;
        if (!string.Equals(roleName, _appStrings.RoleMentee, StringComparison.Ordinal))
        {
            throw new AppValidationException(_appStrings.MenteeRoleRequired);
        }

        return user;
    }
}
