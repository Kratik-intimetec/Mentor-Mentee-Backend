using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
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

    public async Task<User?> GetByIdAsync(int userId) =>
        await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

    public async Task<User?> GetByIdWithCertificatesAsync(int userId) =>
        await _context.Users
            .Include(u => u.MentorCertificates)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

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

    public async Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateMentorSkillsAsync(
        User user,
        IReadOnlyList<MentorCertificate> certificatesToRemove)
    {
        if (certificatesToRemove.Count > 0)
        {
            _context.MentorCertificates.RemoveRange(certificatesToRemove);
        }

        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteUserGraphAsync(int userId)
    {
        IDbContextTransaction? transaction = null;
        if (_context.Database.IsRelational())
        {
            transaction = await _context.Database.BeginTransactionAsync();
        }

        try
        {
            var user = await _context.Users
                .Include(u => u.MentorCertificates)
                .Include(u => u.UserRoles)
                .Include(u => u.QuizAttempts)
                .ThenInclude(a => a.Questions)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user is null)
            {
                return;
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }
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

    public async Task<IReadOnlyList<User>> GetExpiredIncompleteMentorsAsync(
        DateTime createdBeforeUtc,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.MentorCertificates)
            .Include(u => u.QuizAttempts)
            .ThenInclude(a => a.Questions)
            .Where(u =>
                (u.Status == UserStatus.PendingQuiz || u.Status == UserStatus.Failed)
                && u.CreatedAtUtc < createdBeforeUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetActiveMentorsAsync(string mentorRoleName) =>
        await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Where(u =>
                u.Status == UserStatus.Active
                && u.UserRoles.Any(ur => ur.Role.Name == mentorRoleName))
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .ToListAsync();
}
