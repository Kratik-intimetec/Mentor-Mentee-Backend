using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResult> LoginAsync(LoginRequestDto request);

    Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request);
}
