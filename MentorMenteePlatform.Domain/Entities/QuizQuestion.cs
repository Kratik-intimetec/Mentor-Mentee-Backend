namespace MentorMenteePlatform.Domain.Entities;

public class QuizQuestion
{
    public int Id { get; set; }
    public int QuizAttemptId { get; set; }
    public QuizAttempt QuizAttempt { get; set; } = null!;
    public string SkillName { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public string Options { get; set; } = string.Empty;
    public string CorrectOption { get; set; } = string.Empty;
}
