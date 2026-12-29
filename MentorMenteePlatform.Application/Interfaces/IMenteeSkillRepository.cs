using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMenteeSkillRepository
{
    Task<IReadOnlyList<MenteeSkill>> GetAllAsync();

    Task<IReadOnlyList<MenteeSkill>> GetByIdsAsync(IReadOnlyCollection<int> ids);
}
