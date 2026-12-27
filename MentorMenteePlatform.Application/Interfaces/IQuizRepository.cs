using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IQuizRepository
{
    Task<QuizAttempt?> GetOpenAttemptWithQuestionsAsync(int userId);

    Task<QuizAttempt?> GetLatestSubmittedAttemptAsync(int userId);

    Task<QuizAttempt?> GetAttemptWithQuestionsAsync(int attemptId, int userId);

    Task<QuizAttempt> CreateAttemptAsync(QuizAttempt attempt, IReadOnlyList<QuizQuestion> questions);

    Task UpdateAttemptAsync(QuizAttempt attempt);

    Task SaveAttemptAndUserAsync(QuizAttempt attempt, User user);

    Task DeleteAttemptAsync(QuizAttempt attempt);

    Task DeleteAttemptsForUserAsync(int userId);
}
