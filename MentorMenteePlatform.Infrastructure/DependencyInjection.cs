using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Interfaces;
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

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IMenteeSkillRepository, MenteeSkillRepository>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISkillService, SkillService>();

        return services;
    }
}
