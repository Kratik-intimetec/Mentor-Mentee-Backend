using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MentorMenteePlatform.Infrastructure.Data;

public static class DbInitializer
{
    private static readonly string[] SeedMenteeSkillNames =
    [
        "Python",
        "Java",
        "C++",
        "Generative AI",
        "PHP"
    ];

    private static readonly string[] SeedMentorSkillNames =
    [
        "C++",
        "Java",
        "Python",
        "Node.js",
        "React.js"
    ];

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var appStrings = scope.ServiceProvider.GetRequiredService<IAppStrings>();

        await context.Database.MigrateAsync();

        await SeedRolesAsync(context, appStrings);
        await SeedMenteeSkillsAsync(context);
        await SeedMentorSkillsAsync(context);
    }

    private static async Task SeedRolesAsync(ApplicationDbContext context, IAppStrings appStrings)
    {
        if (await context.Roles.AnyAsync())
        {
            return;
        }

        context.Roles.AddRange(
            new Role { Name = appStrings.RoleMentor },
            new Role { Name = appStrings.RoleMentee });
        await context.SaveChangesAsync();
    }

    private static async Task SeedMenteeSkillsAsync(ApplicationDbContext context)
    {
        if (await context.MenteeSkills.AnyAsync())
        {
            return;
        }

        context.MenteeSkills.AddRange(SeedMenteeSkillNames.Select(name => new MenteeSkill { Name = name }));
        await context.SaveChangesAsync();
    }

    private static async Task SeedMentorSkillsAsync(ApplicationDbContext context)
    {
        if (await context.MentorSkills.AnyAsync())
        {
            return;
        }

        context.MentorSkills.AddRange(SeedMentorSkillNames.Select(name => new MentorSkill { Name = name }));
        await context.SaveChangesAsync();
    }
}
