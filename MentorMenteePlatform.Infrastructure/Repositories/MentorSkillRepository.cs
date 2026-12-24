using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class MentorSkillRepository : IMentorSkillRepository
{
    private readonly ApplicationDbContext _context;

    public MentorSkillRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<MentorSkill>> GetAllAsync()
    {
        return await _context.MentorSkills
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();
    }
}
