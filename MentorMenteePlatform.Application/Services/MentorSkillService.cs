using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Application.Services;

public class MentorSkillService : IMentorSkillService
{
    private readonly IMentorSkillRepository _mentorSkillRepository;

    public MentorSkillService(IMentorSkillRepository mentorSkillRepository)
    {
        _mentorSkillRepository = mentorSkillRepository;
    }

    public async Task<IReadOnlyList<SkillDto>> GetSkillsAsync()
    {
        var skills = await _mentorSkillRepository.GetAllAsync();
        return skills
            .Select(skill => new SkillDto { Id = skill.Id, Name = skill.Name })
            .ToList();
    }
}
