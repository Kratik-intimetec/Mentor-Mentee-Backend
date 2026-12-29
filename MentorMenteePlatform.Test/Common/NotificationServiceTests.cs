using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using Moq;

namespace MentorMenteePlatform.Test.Common;

[TestFixture]
public class NotificationServiceTests
{
    [Test]
    public async Task GetForUserAsync_ReturnsNewestFirstMapped()
    {
        var repo = new Mock<INotificationRepository>();
        repo.Setup(x => x.GetForUserNewestFirstAsync(7)).ReturnsAsync(
        [
            new Notification
            {
                Id = 2,
                UserId = 7,
                Message = "Newer",
                IsRead = false,
                CreatedAtUtc = DateTime.UtcNow
            },
            new Notification
            {
                Id = 1,
                UserId = 7,
                Message = "Older",
                IsRead = true,
                CreatedAtUtc = DateTime.UtcNow.AddMinutes(-5)
            }
        ]);
        var service = new NotificationService(repo.Object);

        var items = await service.GetForUserAsync(7);

        Assert.That(items, Has.Count.EqualTo(2));
        Assert.That(items[0].Message, Is.EqualTo("Newer"));
        Assert.That(items[0].IsRead, Is.False);
    }

    [Test]
    public async Task MarkAllReadAsync_DelegatesToRepositoryForCallerOnly()
    {
        var repo = new Mock<INotificationRepository>();
        repo.Setup(x => x.MarkAllReadForUserAsync(7)).Returns(Task.CompletedTask);
        var service = new NotificationService(repo.Object);

        await service.MarkAllReadAsync(7);

        repo.Verify(x => x.MarkAllReadForUserAsync(7), Times.Once);
    }
}
