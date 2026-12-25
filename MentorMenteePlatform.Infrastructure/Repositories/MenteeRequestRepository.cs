using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class MenteeRequestRepository : IMenteeRequestRepository
{
    private readonly ApplicationDbContext _context;

    public MenteeRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> CountPendingForMentorAsync(int mentorUserId) =>
        await _context.MenteeRequests
            .AsNoTracking()
            .CountAsync(r =>
                r.MentorUserId == mentorUserId
                && r.Status == MenteeRequestStatus.Pending);

    public async Task<IReadOnlyList<MenteeRequest>> GetPendingForMentorAsync(int mentorUserId) =>
        await _context.MenteeRequests
            .AsNoTracking()
            .Include(r => r.Mentee)
            .Where(r =>
                r.MentorUserId == mentorUserId
                && r.Status == MenteeRequestStatus.Pending)
            .OrderBy(r => r.CreatedAtUtc)
            .ToListAsync();

    public async Task<MenteeRequest?> GetByIdForMentorAsync(int requestId, int mentorUserId) =>
        await _context.MenteeRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.MentorUserId == mentorUserId);

    public async Task UpdateAsync(MenteeRequest request)
    {
        _context.MenteeRequests.Update(request);
        await _context.SaveChangesAsync();
    }
}
