using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
}