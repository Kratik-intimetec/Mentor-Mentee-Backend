using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using MentorMenteePlatform.Infrastructure.Data;
using MentorMenteePlatform.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Test.Repositories;

[TestFixture]
public class UserRepositoryMentorTests
{
    [Test]
    public async Task CreateWithRoleAsync_PersistsMentorCertificatesWithUser()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();

        var role = await SeedMentorRoleAsync(context);
        var repository = new UserRepository(context);
        var user = CreateMentorUser("mentor@example.com", UserStatus.PendingQuiz);

        var created = await repository.CreateWithRoleAsync(
            user,
            role.Id,
            [
                new MentorCertificate
                {
                    SkillName = "Python",
                    FileName = "python.pdf",
                    FilePath = "App_Data/python.pdf",
                    ContentType = "application/pdf",
                    UploadedAt = DateTime.UtcNow
                }
            ]);

        Assert.That(created.Id, Is.GreaterThan(0));
        Assert.That(await context.UserRoles.CountAsync(), Is.EqualTo(1));
        Assert.That(await context.MentorCertificates.CountAsync(), Is.EqualTo(1));
        Assert.That(
            (await context.MentorCertificates.SingleAsync()).UserId,
            Is.EqualTo(created.Id));
    }

    [Test]
    public async Task CreateWithRoleAsync_RoundTripsPendingQuizStatus()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await using (var context = CreateContext(databaseName))
        {
            await context.Database.EnsureCreatedAsync();
            var role = await SeedMentorRoleAsync(context);
            var repository = new UserRepository(context);

            await repository.CreateWithRoleAsync(
                CreateMentorUser("pending.quiz@example.com", UserStatus.PendingQuiz),
                role.Id);
        }

        await using (var context = CreateContext(databaseName))
        {
            var stored = await context.Users.SingleAsync(u => u.Email == "pending.quiz@example.com");
            Assert.That(stored.Status, Is.EqualTo(UserStatus.PendingQuiz));
        }
    }

    private static ApplicationDbContext CreateContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString("N"))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<Role> SeedMentorRoleAsync(ApplicationDbContext context)
    {
        var role = new Role { Name = "Mentor" };
        context.Roles.Add(role);
        await context.SaveChangesAsync();
        return role;
    }

    private static User CreateMentorUser(string email, UserStatus status) =>
        new()
        {
            Email = email,
            FirstName = "Mentor",
            LastName = "Person",
            Skills = "Python",
            YearsOfExperience = 6,
            Status = status,
            CreatedAtUtc = DateTime.UtcNow,
            PasswordHash = "hash"
        };
}
