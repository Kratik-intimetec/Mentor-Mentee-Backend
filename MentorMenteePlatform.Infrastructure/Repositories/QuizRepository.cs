using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Infrastructure.Repositories;

public class QuizRepository : IQuizRepository
{
    private readonly ApplicationDbContext _context;

    public QuizRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<QuizAttempt?> GetOpenAttemptWithQuestionsAsync(int userId) =>
        await _context.QuizAttempts
            .Include(a => a.Questions)
            .Where(a => a.UserId == userId && a.SubmittedAt == null)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync();

    public async Task<QuizAttempt?> GetLatestSubmittedAttemptAsync(int userId) =>
        await _context.QuizAttempts
            .Include(a => a.Questions)
            .Where(a => a.UserId == userId && a.SubmittedAt != null)
            .OrderByDescending(a => a.SubmittedAt)
            .FirstOrDefaultAsync();

    public async Task<QuizAttempt?> GetAttemptWithQuestionsAsync(int attemptId, int userId) =>
        await _context.QuizAttempts
            .Include(a => a.Questions)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == userId);

    public async Task<QuizAttempt> CreateAttemptAsync(
        QuizAttempt attempt,
        IReadOnlyList<QuizQuestion> questions)
    {
        foreach (var question in questions)
        {
            attempt.Questions.Add(question);
        }

        _context.QuizAttempts.Add(attempt);
        await _context.SaveChangesAsync();
        return attempt;
    }

    public async Task UpdateAttemptAsync(QuizAttempt attempt)
    {
        _context.QuizAttempts.Update(attempt);
        await _context.SaveChangesAsync();
    }

    public async Task SaveAttemptAndUserAsync(QuizAttempt attempt, User user)
    {
        _context.QuizAttempts.Update(attempt);
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAttemptAsync(QuizAttempt attempt)
    {
        var tracked = await _context.QuizAttempts
            .Include(a => a.Questions)
            .FirstOrDefaultAsync(a => a.Id == attempt.Id);

        if (tracked is null)
        {
            return;
        }

        _context.QuizAttempts.Remove(tracked);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAttemptsForUserAsync(int userId)
    {
        var attempts = await _context.QuizAttempts
            .Include(a => a.Questions)
            .Where(a => a.UserId == userId)
            .ToListAsync();

        if (attempts.Count == 0)
        {
            return;
        }

        _context.QuizAttempts.RemoveRange(attempts);
        await _context.SaveChangesAsync();
    }
}
