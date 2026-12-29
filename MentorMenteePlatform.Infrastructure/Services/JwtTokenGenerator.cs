using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MentorMenteePlatform.Infrastructure.Services;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _jwtSettings;
    private readonly QuizOptions _quizOptions;

    public JwtTokenGenerator(IOptions<JwtSettings> jwtOptions, IOptions<QuizOptions> quizOptions)
    {
        _jwtSettings = jwtOptions.Value;
        _quizOptions = quizOptions.Value;
    }

    public string GenerateToken(User user, string roleName) =>
        CreateToken(user, roleName, TokenPurposes.Access, _jwtSettings.ExpiryMinutes);

    public string GenerateQuizToken(User user, string roleName) =>
        CreateToken(user, roleName, TokenPurposes.Quiz, _quizOptions.QuizTokenExpiryMinutes);

    private string CreateToken(User user, string roleName, string tokenPurpose, int expiryMinutes)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}".Trim()),
            new(TokenPurposes.ClaimType, tokenPurpose)
        };

        if (!string.IsNullOrWhiteSpace(roleName))
        {
            claims.Add(new Claim(ClaimTypes.Role, roleName));
        }

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(Math.Max(1, expiryMinutes)),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
