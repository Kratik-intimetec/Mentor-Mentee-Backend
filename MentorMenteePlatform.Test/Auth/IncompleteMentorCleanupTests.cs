using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using MentorMenteePlatform.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MentorMenteePlatform.Test.Auth;

[TestFixture]
public class IncompleteMentorCleanupTests
{
    [Test]
    public async Task CleanupAsync_DeletesExpiredPendingAndFailedMentors()
    {
        var users = new Mock<IUserRepository>();
        var quizzes = new Mock<IQuizRepository>();
        var files = new Mock<IPendingCertificateStore>();
        var path = Path.Combine(Path.GetTempPath(), $"cleanup-{Guid.NewGuid():N}.pdf");
        await File.WriteAllTextAsync(path, "x");

        users.Setup(x => x.GetExpiredIncompleteMentorsAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new User
                {
                    Id = 10,
                    Status = UserStatus.PendingQuiz,
                    MentorCertificates = [new MentorCertificate { FilePath = path }]
                }
            ]);
        files.Setup(x => x.TryDeleteFile(path)).Callback<string>(p =>
        {
            if (File.Exists(p))
            {
                File.Delete(p);
            }
        });

        var services = new ServiceCollection();
        services.AddSingleton(users.Object);
        services.AddSingleton(quizzes.Object);
        services.AddSingleton(files.Object);
        var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        var cleanup = new IncompleteMentorCleanupService(
            scopeFactory,
            Options.Create(new QuizOptions { IncompleteRegistrationExpiryHours = 24 }),
            NullLogger<IncompleteMentorCleanupService>.Instance);

        await cleanup.CleanupAsync(CancellationToken.None);

        quizzes.Verify(x => x.DeleteAttemptsForUserAsync(10), Times.Once);
        users.Verify(x => x.DeleteUserGraphAsync(10), Times.Once);
        files.Verify(x => x.TryDeleteFile(path), Times.Once);
        Assert.That(File.Exists(path), Is.False);
    }
}
