using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using MentorMenteePlatform.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Test.Repositories;

[TestFixture]
public class UserRepositoryTests
{
    [Test]
    public async Task GetByEmailAsync_MatchesStoredUser_WhenLookupDiffersByCaseAndWhitespace()
    {
        const string canonicalEmail = "test.user@example.com";
        var databaseName = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        await using var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.Users.Add(new User
        {
            Email = EmailNormalizer.Normalize(canonicalEmail),
            FirstName = "Test",
            LastName = "User",
            Skills = string.Empty,
            PasswordHash = "hash"
        });
        await context.SaveChangesAsync();

        var repository = new UserRepository(context);
        var user = await repository.GetByEmailAsync($"  {canonicalEmail.ToUpperInvariant()}  ");

        Assert.That(user, Is.Not.Null);
        Assert.That(user!.Email, Is.EqualTo(canonicalEmail));
    }

    [Test]
    public void SaveChanges_WithAcceptAllChangesOnSuccess_NormalizesUserEmail()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        context.Users.Add(new User
        {
            Email = "  Foo@Bar.com  ",
            FirstName = "Test",
            LastName = "User",
            Skills = string.Empty,
            PasswordHash = "hash"
        });

        context.SaveChanges(acceptAllChangesOnSuccess: true);

        Assert.That(context.Users.Single().Email, Is.EqualTo("foo@bar.com"));
    }

    [Test]
    public async Task SaveChangesAsync_WithAcceptAllChangesOnSuccess_NormalizesUserEmail()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        await using var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.Users.Add(new User
        {
            Email = "  Foo@Bar.com  ",
            FirstName = "Test",
            LastName = "User",
            Skills = string.Empty,
            PasswordHash = "hash"
        });

        await context.SaveChangesAsync(acceptAllChangesOnSuccess: true);

        Assert.That(context.Users.Single().Email, Is.EqualTo("foo@bar.com"));
    }
}