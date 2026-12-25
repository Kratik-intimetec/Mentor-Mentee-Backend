using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class MentorshipRepository : IMentorshipRepository
{
    private readonly ApplicationDbContext _context;

    public MentorshipRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Mentorship?> GetLatestActiveForMenteeAsync(int menteeUserId) =>
        await _context.Mentorships
            .AsNoTracking()
            .Include(m => m.Mentor)
            .Where(m => m.MenteeUserId == menteeUserId && m.Status == MentorshipStatus.Active)
            .OrderByDescending(m => m.CreatedAtUtc)
            .FirstOrDefaultAsync();

    public async Task<int> CountUpcomingSessionsForMenteeAsync(int menteeUserId, DateTime utcNow) =>
        await _context.MentorshipSessions
            .AsNoTracking()
            .Where(s =>
                s.Mentorship.MenteeUserId == menteeUserId
                && s.StartsAtUtc >= utcNow)
            .CountAsync();

    public async Task<IReadOnlyList<MentorshipSession>> GetUpcomingSessionsForMenteeAsync(
        int menteeUserId,
        DateTime utcNow) =>
        await _context.MentorshipSessions
            .AsNoTracking()
            .Include(s => s.Mentorship)
            .ThenInclude(m => m.Mentor)
            .Where(s =>
                s.Mentorship.MenteeUserId == menteeUserId
                && s.StartsAtUtc >= utcNow)
            .OrderBy(s => s.StartsAtUtc)
            .ToListAsync();
}
