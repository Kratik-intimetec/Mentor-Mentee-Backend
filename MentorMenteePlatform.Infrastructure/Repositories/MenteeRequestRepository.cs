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

    public async Task<IReadOnlyList<MenteeRequest>> GetPendingForMenteeAsync(int menteeUserId) =>
        await _context.MenteeRequests
            .AsNoTracking()
            .Where(r =>
                r.MenteeUserId == menteeUserId
                && r.Status == MenteeRequestStatus.Pending)
            .ToListAsync();

    public async Task<MenteeRequest?> GetPendingPairAsync(int menteeUserId, int mentorUserId) =>
        await _context.MenteeRequests
            .FirstOrDefaultAsync(r =>
                r.MenteeUserId == menteeUserId
                && r.MentorUserId == mentorUserId
                && r.Status == MenteeRequestStatus.Pending);

    public async Task<MenteeRequest?> GetByIdForMentorAsync(int requestId, int mentorUserId) =>
        await _context.MenteeRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.MentorUserId == mentorUserId);

    public async Task AddAsync(MenteeRequest request, bool saveChanges = true)
    {
        _context.MenteeRequests.Add(request);
        if (saveChanges)
        {
            await _context.SaveChangesAsync();
        }
    }

    public async Task UpdateAsync(MenteeRequest request, bool saveChanges = true)
    {
        _context.MenteeRequests.Update(request);
        if (saveChanges)
        {
            await _context.SaveChangesAsync();
        }
    }

    public async Task CancelPendingForMenteeExceptAsync(
        int menteeUserId,
        int exceptRequestId,
        bool saveChanges = true)
    {
        var pending = await _context.MenteeRequests
            .Where(r =>
                r.MenteeUserId == menteeUserId
                && r.Status == MenteeRequestStatus.Pending
                && r.Id != exceptRequestId)
            .ToListAsync();

        foreach (var request in pending)
        {
            request.Status = MenteeRequestStatus.Cancelled;
        }

        if (saveChanges && pending.Count > 0)
        {
            await _context.SaveChangesAsync();
        }
    }

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
}
