namespace MentorMenteePlatform.Application.DTOs;

public class LoginResponseDto
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    /// <summary>access = full session; quiz = onboarding quiz only.</summary>
    public string TokenPurpose { get; set; } = "access";
}
