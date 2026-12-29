using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Infrastructure.Data;
using MentorMenteePlatform.Infrastructure.Repositories;
using MentorMenteePlatform.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MentorMenteePlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IAppStrings, AppStrings>();
        services.Configure<MentorOnboardingOptions>(configuration.GetSection(MentorOnboardingOptions.SectionName));
        services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));
        services.Configure<QuizOptions>(configuration.GetSection(QuizOptions.SectionName));

        services.AddDbContext<ApplicationDbContext>((_, options) =>
        {
            if (string.Equals(configuration["Testing:UseInMemoryDatabase"], "true", StringComparison.OrdinalIgnoreCase))
            {
                var databaseName = configuration["Testing:DatabaseName"] ?? "MentorMentee_IntegrationTests";
                options.UseInMemoryDatabase(databaseName);
                return;
            }

            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddSingleton<IPendingCertificateStore, PendingCertificateStore>();
        services.AddHttpClient<ICertificateVerifier, GeminiCertificateVerifier>((sp, client) =>
        {
            var gemini = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<GeminiOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, gemini.TimeoutSeconds));
        });
        services.AddHttpClient<IQuizGenerator, GeminiQuizGenerator>((sp, client) =>
        {
            var gemini = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<GeminiOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, gemini.TimeoutSeconds));
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IMenteeSkillRepository, MenteeSkillRepository>();
        services.AddScoped<IMentorSkillRepository, MentorSkillRepository>();
        services.AddScoped<IMentorshipRepository, MentorshipRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IFeedbackRepository, FeedbackRepository>();
        services.AddScoped<IMenteeRequestRepository, MenteeRequestRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISkillService, SkillService>();
        services.AddScoped<IMentorSkillService, MentorSkillService>();
        services.AddScoped<IMentorCertificateService, MentorCertificateService>();
        services.AddScoped<IMentorQuizService, MentorQuizService>();
        services.AddScoped<IMenteeDashboardService, MenteeDashboardService>();
        services.AddScoped<IMenteeProfileService, MenteeProfileService>();
        services.AddScoped<IMentorDashboardService, MentorDashboardService>();
        services.AddScoped<IMentorSessionService, MentorSessionService>();
        services.AddScoped<IMenteeSessionService, MenteeSessionService>();
        services.AddScoped<IFeedbackHistoryService, FeedbackHistoryService>();
        services.AddScoped<IMentorRatingService, MentorRatingService>();
        services.AddScoped<IMentorProfileService, MentorProfileService>();
        services.AddScoped<IMenteeMentorshipService, MenteeMentorshipService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddHostedService<IncompleteMentorCleanupService>();

        return services;
    }
}
