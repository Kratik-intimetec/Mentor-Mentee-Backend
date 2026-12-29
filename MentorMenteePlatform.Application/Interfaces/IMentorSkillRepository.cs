using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorSkillRepository
{
    Task<IReadOnlyList<MentorSkill>> GetAllAsync();
}
