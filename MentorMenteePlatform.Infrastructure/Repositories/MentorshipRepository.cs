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

    public async Task<int> CountActiveMentorshipsForMentorAsync(int mentorUserId) =>
        await _context.Mentorships
            .AsNoTracking()
            .CountAsync(m => m.MentorUserId == mentorUserId && m.Status == MentorshipStatus.Active);

    public async Task<IReadOnlyList<Mentorship>> GetActiveMentorshipsForMentorAsync(int mentorUserId) =>
        await _context.Mentorships
            .AsNoTracking()
            .Include(m => m.Mentee)
            .Where(m => m.MentorUserId == mentorUserId && m.Status == MentorshipStatus.Active)
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToListAsync();

    public async Task<int> CountSessionsInRangeForMentorAsync(
        int mentorUserId,
        DateTime rangeStartUtc,
        DateTime rangeEndExclusiveUtc) =>
        await _context.MentorshipSessions
            .AsNoTracking()
            .CountAsync(s =>
                s.Mentorship.MentorUserId == mentorUserId
                && s.StartsAtUtc >= rangeStartUtc
                && s.StartsAtUtc < rangeEndExclusiveUtc);

    public async Task<IReadOnlyList<MentorshipSession>> GetUpcomingSessionsForMentorAsync(
        int mentorUserId,
        DateTime utcNow,
        int take) =>
        await _context.MentorshipSessions
            .AsNoTracking()
            .Include(s => s.Mentorship)
            .ThenInclude(m => m.Mentee)
            .Where(s =>
                s.Mentorship.MentorUserId == mentorUserId
                && s.StartsAtUtc >= utcNow)
            .OrderBy(s => s.StartsAtUtc)
            .Take(take)
            .ToListAsync();

    public async Task<IReadOnlyList<MentorshipSession>> GetPastSessionsWithoutFeedbackForMentorAsync(
        int mentorUserId,
        DateTime utcNow)
    {
        var feedbackSessionIds = _context.SessionFeedbacks
            .AsNoTracking()
            .Where(f => f.MentorUserId == mentorUserId)
            .Select(f => f.SessionId);

        return await _context.MentorshipSessions
            .AsNoTracking()
            .Include(s => s.Mentorship)
            .ThenInclude(m => m.Mentee)
            .Where(s =>
                s.Mentorship.MentorUserId == mentorUserId
                && s.StartsAtUtc < utcNow
                && !feedbackSessionIds.Contains(s.Id))
            .OrderByDescending(s => s.StartsAtUtc)
            .ToListAsync();
    }

    public async Task<Mentorship?> GetActiveMentorshipAsync(int mentorUserId, int menteeUserId) =>
        await _context.Mentorships
            .FirstOrDefaultAsync(m =>
                m.MentorUserId == mentorUserId
                && m.MenteeUserId == menteeUserId
                && m.Status == MentorshipStatus.Active);

    public async Task<Mentorship> CreateMentorshipAsync(Mentorship mentorship, bool saveChanges = true)
    {
        _context.Mentorships.Add(mentorship);
        if (saveChanges)
        {
            await _context.SaveChangesAsync();
        }

        return mentorship;
    }

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
}
