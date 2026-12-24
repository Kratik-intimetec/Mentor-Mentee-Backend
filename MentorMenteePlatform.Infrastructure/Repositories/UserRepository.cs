using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        var normalizedEmail = EmailNormalizer.Normalize(email);
        return await _context.Users.AnyAsync(u => u.Email == normalizedEmail);
    }

    public async Task<User> CreateWithRoleAsync(
        User user,
        int roleId,
        IReadOnlyList<MentorCertificate>? certificates = null)
    {
        IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
        {
            transaction = await _context.Database.BeginTransactionAsync();
        }

        try
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _context.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = roleId
            });

            if (certificates is { Count: > 0 })
            {
                foreach (var certificate in certificates)
                {
                    certificate.UserId = user.Id;
                    _context.MentorCertificates.Add(certificate);
                }
            }

            await _context.SaveChangesAsync();

            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            return user;
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }
}
