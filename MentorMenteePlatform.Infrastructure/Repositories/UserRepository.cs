using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var normalizedEmail = EmailNormalizer.Normalize(email);

        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);
    }
}
