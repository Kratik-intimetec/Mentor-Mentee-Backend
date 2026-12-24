using MentorMenteePlatform.Domain.Entities;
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
        var databaseName = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        await using var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var role = new Role { Name = "Mentor" };
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var repository = new UserRepository(context);
        var user = new User
        {
            Email = "mentor@example.com",
            FirstName = "Mentor",
            LastName = "Person",
            Skills = "Python",
            YearsOfExperience = 6,
            PasswordHash = "hash"
        };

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
}
