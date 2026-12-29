using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface ISkillService
{
    Task<IReadOnlyList<SkillDto>> GetSkillsAsync();
}