namespace MentorMenteePlatform.Application.Models;

public class QuizOptions
{
    public const string SectionName = "Quiz";

    public int QuestionCount { get; set; } = 10;
    public int OptionsPerQuestion { get; set; } = 4;
    /// <summary>Pass requires score strictly greater than this percentage.</summary>
    public int PassMarkExclusivePercent { get; set; } = 85;
    public int IncompleteRegistrationExpiryHours { get; set; } = 24;
    public int QuizTokenExpiryMinutes { get; set; } = 60;
    public int MaxSkillNameLength { get; set; } = 100;
    public int GeminiRetryCount { get; set; } = 1;
}

public static class TokenPurposes
{
    public const string Access = "access";
    public const string Quiz = "quiz";
    public const string ClaimType = "token_use";
}
