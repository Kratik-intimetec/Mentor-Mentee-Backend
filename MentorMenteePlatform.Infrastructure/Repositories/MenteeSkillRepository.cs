using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class MenteeSkillRepository : IMenteeSkillRepository
{
    private readonly ApplicationDbContext _context;

    public MenteeSkillRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<MenteeSkill>> GetAllAsync()
    {
        return await _context.MenteeSkills
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<MenteeSkill>> GetByIdsAsync(IReadOnlyCollection<int> ids)
    {
        return await _context.MenteeSkills
            .AsNoTracking()
            .Where(s => ids.Contains(s.Id))
            .ToListAsync();
    }
}
