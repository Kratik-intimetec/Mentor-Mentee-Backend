using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user, string roleName);
}
