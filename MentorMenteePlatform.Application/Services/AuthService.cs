using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Application.Services;

public class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<LoginResult> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        var passwordHash = user?.PasswordHash ?? _passwordHasher.TimingSafeDummyHash;
        var passwordValid = _passwordHasher.Verify(request.Password, passwordHash);

        if (user is null || !passwordValid)
        {
            return LoginResult.Failed(InvalidCredentialsMessage);
        }

        return LoginResult.Succeeded(new LoginResponseDto
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Token = _jwtTokenGenerator.GenerateToken(user)
        });
    }
}