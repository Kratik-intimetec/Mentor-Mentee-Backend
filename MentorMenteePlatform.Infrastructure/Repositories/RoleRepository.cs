using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly ApplicationDbContext _context;

    public RoleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Role?> GetByNameAsync(string name)
    {
        return await _context.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Name == name);
    }
}
