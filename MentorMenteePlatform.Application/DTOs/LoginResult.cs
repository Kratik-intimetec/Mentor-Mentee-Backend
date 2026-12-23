namespace MentorMenteePlatform.Application.DTOs;

public sealed class LoginResult
{
    public LoginResponseDto? Success { get; init; }

    public LoginErrorResponseDto? Error { get; init; }

    public static LoginResult Succeeded(LoginResponseDto success) => new() { Success = success };

    public static LoginResult Failed(string message) =>
        new() { Error = new LoginErrorResponseDto { Message = message } };
}