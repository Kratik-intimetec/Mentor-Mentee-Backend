using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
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
        IPendingCertificateStore? pendingCertificateStore = null,
        IAppStrings? appStrings = null,
        MentorOnboardingOptions? mentorOptions = null)
    {
        return new AuthService(
            userRepository,
            roleRepository ?? new Mock<IRoleRepository>().Object,
            menteeSkillRepository ?? new Mock<IMenteeSkillRepository>().Object,
            pendingCertificateStore ?? new Mock<IPendingCertificateStore>().Object,
            passwordHasher ?? new BcryptPasswordHasher(),
            new JwtTokenGenerator(
                Options.Create(TestJwtSettings.Default),
                Options.Create(new QuizOptions())),
            appStrings ?? new AppStrings(),
            Options.Create(mentorOptions ?? new MentorOnboardingOptions()));
    }
}
