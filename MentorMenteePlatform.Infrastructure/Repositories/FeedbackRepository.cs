using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class FeedbackRepository : IFeedbackRepository
{
    private readonly ApplicationDbContext _context;

    public FeedbackRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Feedback>> GetReceivedByUserAsync(int toUserId) =>
        await _context.Feedbacks
            .AsNoTracking()
            .Include(f => f.FromUser)
            .Include(f => f.Session)
            .Where(f => f.ToUserId == toUserId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

    public async Task<IReadOnlyDictionary<int, decimal>> GetReceivedRatingAveragesAsync(
        IReadOnlyCollection<int> mentorUserIds)
    {
        if (mentorUserIds.Count == 0)
        {
            return new Dictionary<int, decimal>();
        }

        var averages = await _context.Feedbacks
            .AsNoTracking()
            .Where(f => mentorUserIds.Contains(f.ToUserId))
            .GroupBy(f => f.ToUserId)
            .Select(g => new
            {
                MentorId = g.Key,
                Average = g.Average(f => (decimal)f.Rating)
            })
            .ToListAsync();

        return averages.ToDictionary(row => row.MentorId, row => row.Average);
    }

    public async Task<IReadOnlyList<(int SessionId, int ToUserId)>> GetSubmittedPairsByFromUserAsync(
        int fromUserId)
    {
        var rows = await _context.Feedbacks
            .AsNoTracking()
            .Where(f => f.FromUserId == fromUserId)
            .Select(f => new { f.SessionId, f.ToUserId })
            .ToListAsync();

        return rows.Select(r => (r.SessionId, r.ToUserId)).ToList();
    }

    public async Task<bool> ExistsAsync(int sessionId, int fromUserId, int toUserId) =>
        await _context.Feedbacks
            .AsNoTracking()
            .AnyAsync(f =>
                f.SessionId == sessionId
                && f.FromUserId == fromUserId
                && f.ToUserId == toUserId);

    public async Task AddAsync(Feedback feedback, bool saveChanges = true)
    {
        _context.Feedbacks.Add(feedback);
        if (saveChanges)
        {
            await _context.SaveChangesAsync();
        }
    }
}
