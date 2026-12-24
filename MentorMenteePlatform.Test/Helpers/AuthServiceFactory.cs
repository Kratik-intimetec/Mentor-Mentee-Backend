using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Infrastructure.Services;
using Microsoft.Extensions.Options;
using Moq;

namespace MentorMenteePlatform.Test.Helpers;

public static class AuthServiceFactory
{
    public static AuthService Create(
        IUserRepository userRepository,
        IPasswordHasher? passwordHasher = null,
        IRoleRepository? roleRepository = null,
        IMenteeSkillRepository? menteeSkillRepository = null,
        IAppStrings? appStrings = null)
    {
        return new AuthService(
            userRepository,
            roleRepository ?? new Mock<IRoleRepository>().Object,
            menteeSkillRepository ?? new Mock<IMenteeSkillRepository>().Object,
            passwordHasher ?? new BcryptPasswordHasher(),
            new JwtTokenGenerator(Options.Create(TestJwtSettings.Default)),
            appStrings ?? new AppStrings());
    }
}
