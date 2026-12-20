namespace MentorMenteePlatform.Application.DTOs;

public class LoginResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? UserId { get; set; }
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? Token { get; set; }
}