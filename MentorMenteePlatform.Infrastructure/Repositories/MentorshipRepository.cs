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
