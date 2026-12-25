namespace MentorMenteePlatform.Application.DTOs;

public class QuizQuestionDto
{
    public int Id { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public IReadOnlyList<string> Options { get; set; } = [];
}

public class MentorQuizResponseDto
{
    public int AttemptId { get; set; }
    public IReadOnlyList<QuizQuestionDto> Questions { get; set; } = [];
}

public class QuizAnswerDto
{
    public int QuestionId { get; set; }
    public string SelectedOption { get; set; } = string.Empty;
}

public class MentorQuizSubmitRequestDto
{
    public List<QuizAnswerDto> Answers { get; set; } = [];
}

public class MentorQuizSubmitResponseDto
{
    public int Percentage { get; set; }
    public bool Passed { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Token { get; set; }
    public string? TokenPurpose { get; set; }
}

public class GeneratedQuizQuestion
{
    public string SkillName { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public List<string> Options { get; set; } = [];
    public string CorrectOption { get; set; } = string.Empty;
}
