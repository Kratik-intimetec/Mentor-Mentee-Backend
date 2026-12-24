using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Application.Services;

public class SkillService : ISkillService
{
    private readonly IMenteeSkillRepository _menteeSkillRepository;

    public SkillService(IMenteeSkillRepository menteeSkillRepository)
    {
        _menteeSkillRepository = menteeSkillRepository;
    }

    public async Task<IReadOnlyList<SkillDto>> GetSkillsAsync()
    {
        var skills = await _menteeSkillRepository.GetAllAsync();
        return skills
            .Select(skill => new SkillDto { Id = skill.Id, Name = skill.Name })
            .ToList();
    }
}
