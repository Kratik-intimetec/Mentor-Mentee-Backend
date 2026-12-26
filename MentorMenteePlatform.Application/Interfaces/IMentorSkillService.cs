using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorSkillService
{
    Task<IReadOnlyList<SkillDto>> GetSkillsAsync();
}
