using System.Data;
using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class SessionRepository : ISessionRepository
{
    private readonly ApplicationDbContext _context;

    public SessionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Session>> GetMentorSessionsOverlappingAsync(
        int mentorId,
        DateTime startTimeUtc,
        DateTime endTimeUtc)
    {
        var candidates = await _context.Sessions
            .Where(s => s.MentorId == mentorId && s.StartTimeUtc < endTimeUtc)
            .ToListAsync();

        var durationMinutes = (int)(endTimeUtc - startTimeUtc).TotalMinutes;
        return candidates
            .Where(s => SessionTimeRange.Overlaps(
                s.StartTimeUtc,
                s.DurationMinutes,
                startTimeUtc,
                durationMinutes))
            .ToList();
    }

    public async Task<IReadOnlyList<Session>> GetMentorSessionsOverlappingExcludingAsync(
        int mentorId,
        DateTime startTimeUtc,
        DateTime endTimeUtc,
        int excludeSessionId)
    {
        var candidates = await _context.Sessions
            .Where(s =>
                s.MentorId == mentorId
                && s.Id != excludeSessionId
                && s.StartTimeUtc < endTimeUtc)
            .ToListAsync();

        var durationMinutes = (int)(endTimeUtc - startTimeUtc).TotalMinutes;
        return candidates
            .Where(s => SessionTimeRange.Overlaps(
                s.StartTimeUtc,
                s.DurationMinutes,
                startTimeUtc,
                durationMinutes))
            .ToList();
    }

    public async Task<Session?> GetByIdForMentorAsync(int sessionId, int mentorId) =>
        await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Participants)
            .ThenInclude(p => p.Mentee)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.MentorId == mentorId);

    public async Task<Session?> GetTrackedByIdForMentorAsync(int sessionId, int mentorId) =>
        await _context.Sessions
            .Include(s => s.Participants)
            .ThenInclude(p => p.Mentee)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.MentorId == mentorId);

    public async Task<IReadOnlyList<Session>> GetUpcomingForMentorAsync(int mentorId, DateTime utcNow) =>
        await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Participants)
            .ThenInclude(p => p.Mentee)
            .Where(s =>
                s.MentorId == mentorId
                && s.StartTimeUtc.AddMinutes(s.DurationMinutes) > utcNow)
            .OrderBy(s => s.StartTimeUtc)
            .ToListAsync();

    public async Task<IReadOnlyList<Session>> GetUpcomingForMenteeAsync(
        int menteeId,
        DateTime utcNow,
        int? take)
    {
        var query = _context.Sessions
            .AsNoTracking()
            .Include(s => s.Participants)
            .ThenInclude(p => p.Mentee)
            .Include(s => s.Mentor)
            .Where(s =>
                s.Participants.Any(p => p.MenteeId == menteeId)
                && s.StartTimeUtc.AddMinutes(s.DurationMinutes) > utcNow)
            .OrderBy(s => s.StartTimeUtc);

        if (take is > 0)
        {
            return await query.Take(take.Value).ToListAsync();
        }

        return await query.ToListAsync();
    }

    public async Task<IReadOnlyList<Session>> GetEndedForMentorAsync(int mentorId, DateTime utcNow) =>
        await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Participants)
            .ThenInclude(p => p.Mentee)
            .Where(s =>
                s.MentorId == mentorId
                && s.StartTimeUtc.AddMinutes(s.DurationMinutes) <= utcNow)
            .OrderByDescending(s => s.StartTimeUtc)
            .ToListAsync();

    public async Task<IReadOnlyList<Session>> GetEndedForMenteeAsync(int menteeId, DateTime utcNow) =>
        await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Mentor)
            .Include(s => s.Participants)
            .Where(s =>
                s.Participants.Any(p => p.MenteeId == menteeId)
                && s.StartTimeUtc.AddMinutes(s.DurationMinutes) <= utcNow)
            .OrderByDescending(s => s.StartTimeUtc)
            .ToListAsync();

    public async Task<Session?> GetByIdWithParticipantsAsync(int sessionId) =>
        await _context.Sessions
            .AsNoTracking()
            .Include(s => s.Mentor)
            .Include(s => s.Participants)
            .ThenInclude(p => p.Mentee)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

    public async Task<int> CountForMentorInRangeAsync(
        int mentorId,
        DateTime rangeStartUtc,
        DateTime rangeEndExclusiveUtc) =>
        await _context.Sessions
            .AsNoTracking()
            .CountAsync(s =>
                s.MentorId == mentorId
                && s.StartTimeUtc >= rangeStartUtc
                && s.StartTimeUtc < rangeEndExclusiveUtc);

    public async Task<Session> AddAsync(Session session, bool saveChanges = true)
    {
        _context.Sessions.Add(session);
        if (saveChanges)
        {
            await _context.SaveChangesAsync();
        }

        return session;
    }

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();

    public async Task ExecuteInSerializableTransactionAsync(Func<Task> action)
    {
        // In-memory provider does not support real isolation; still run the action.
        var provider = _context.Database.ProviderName ?? string.Empty;
        if (provider.Contains("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            await action();
            return;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);
        try
        {
            await action();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
