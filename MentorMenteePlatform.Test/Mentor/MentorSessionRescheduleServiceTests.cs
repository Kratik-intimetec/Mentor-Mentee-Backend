using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Moq;

namespace MentorMenteePlatform.Test.Mentor;

[TestFixture]
public class MentorSessionRescheduleServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _users = null!;
    private Mock<IMentorshipRepository> _mentorships = null!;
    private Mock<ISessionRepository> _sessions = null!;
    private Mock<INotificationRepository> _notifications = null!;
    private MentorSessionService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _mentorships = new Mock<IMentorshipRepository>();
        _sessions = new Mock<ISessionRepository>();
        _notifications = new Mock<INotificationRepository>();
        _service = new MentorSessionService(
            _users.Object,
            _mentorships.Object,
            _sessions.Object,
            _notifications.Object,
            _appStrings);

        _sessions
            .Setup(x => x.ExecuteInSerializableTransactionAsync(It.IsAny<Func<Task>>()))
            .Returns<Func<Task>>(action => action());
        _sessions.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);
        _notifications.Setup(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _mentorships.Setup(x => x.GetActiveMentorshipAsync(5, 20))
            .ReturnsAsync(new Mentorship
            {
                MentorUserId = 5,
                MenteeUserId = 20,
                Status = MentorshipStatus.Active
            });
    }

    [Test]
    public async Task Reschedule_Succeeds_ExcludesSelfFromOverlap_AndNotifies()
    {
        var start = DateTime.UtcNow.AddHours(5);
        var existing = TrackedSession(9, DateTime.UtcNow.AddHours(2));
        _sessions.Setup(x => x.GetTrackedByIdForMentorAsync(9, 5)).ReturnsAsync(existing);
        _sessions.Setup(x => x.GetMentorSessionsOverlappingExcludingAsync(
                5, start, start.AddMinutes(45), 9))
            .ReturnsAsync([]);
        _sessions.Setup(x => x.GetByIdForMentorAsync(9, 5))
            .ReturnsAsync(LoadedSession(9, start, MeetingType.Online, "https://meet.example/new"));

        var result = await _service.RescheduleSessionAsync(5, 9, ValidRequest(start));

        Assert.That(result.Id, Is.EqualTo(9));
        Assert.That(existing.StartTimeUtc, Is.EqualTo(start));
        Assert.That(existing.DurationMinutes, Is.EqualTo(45));
        Assert.That(existing.MeetingLink, Is.EqualTo("https://meet.example/new"));
        _notifications.Verify(
            x => x.AddAsync(
                It.Is<Notification>(n =>
                    n.UserId == 20 && n.Message.Contains("rescheduled", StringComparison.OrdinalIgnoreCase)),
                false),
            Times.Once);
        _sessions.Verify(
            x => x.GetMentorSessionsOverlappingAsync(
                It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()),
            Times.Never);
    }

    [Test]
    public void Reschedule_OverlapWithOtherSession_ThrowsConflict_NoNotify()
    {
        var start = DateTime.UtcNow.AddHours(6);
        _sessions.Setup(x => x.GetTrackedByIdForMentorAsync(9, 5))
            .ReturnsAsync(TrackedSession(9, DateTime.UtcNow.AddHours(2)));
        _sessions.Setup(x => x.GetMentorSessionsOverlappingExcludingAsync(
                5, start, start.AddMinutes(45), 9))
            .ReturnsAsync([new Session { Id = 3 }]);

        var ex = Assert.ThrowsAsync<ConflictException>(() =>
            _service.RescheduleSessionAsync(5, 9, ValidRequest(start)));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionTimeConflictMessage));
        _sessions.Verify(x => x.SaveChangesAsync(), Times.Never);
        _notifications.Verify(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public void Reschedule_MissingSession_Throws()
    {
        _sessions.Setup(x => x.GetTrackedByIdForMentorAsync(99, 5)).ReturnsAsync((Session?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() =>
            _service.RescheduleSessionAsync(5, 99, ValidRequest(DateTime.UtcNow.AddHours(2))));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionNotFoundMessage));
    }

    [Test]
    public void Reschedule_EndedSession_Throws()
    {
        var endedStart = DateTime.UtcNow.AddHours(-2);
        _sessions.Setup(x => x.GetTrackedByIdForMentorAsync(9, 5))
            .ReturnsAsync(TrackedSession(9, endedStart));

        var ex = Assert.ThrowsAsync<AppValidationException>(() =>
            _service.RescheduleSessionAsync(5, 9, ValidRequest(DateTime.UtcNow.AddHours(3))));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionAlreadyEndedMessage));
        _sessions.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task GetSession_ReturnsMappedDto()
    {
        var start = DateTime.UtcNow.AddHours(3);
        _sessions.Setup(x => x.GetByIdForMentorAsync(9, 5))
            .ReturnsAsync(LoadedSession(9, start, MeetingType.Offline, null));

        var result = await _service.GetSessionAsync(5, 9);

        Assert.That(result.Id, Is.EqualTo(9));
        Assert.That(result.MeetingType, Is.EqualTo("Offline"));
        Assert.That(result.Participants, Has.Count.EqualTo(1));
    }

    private static RescheduleMentorSessionRequestDto ValidRequest(DateTime start) =>
        new()
        {
            Topic = "Kickoff",
            StartTimeUtc = start,
            DurationMinutes = 45,
            MeetingType = "Online",
            MeetingLink = "https://meet.example/new",
            MenteeUserIds = [20]
        };

    private static User Mentor(int id) => new()
    {
        Id = id,
        FirstName = "Sarah",
        LastName = "Miller",
        Email = "sarah@example.com",
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMentorName } }]
    };

    private static Session TrackedSession(int id, DateTime start) =>
        new()
        {
            Id = id,
            MentorId = 5,
            Topic = "Old topic",
            StartTimeUtc = start,
            DurationMinutes = 30,
            MeetingType = MeetingType.Offline,
            MeetingLink = null,
            Participants =
            [
                new SessionParticipant
                {
                    SessionId = id,
                    MenteeId = 20,
                    Mentee = new User { Id = 20, FirstName = "Yash", LastName = "Gupta", Email = "y@ex.com" }
                }
            ]
        };

    private static Session LoadedSession(int id, DateTime start, MeetingType type, string? link) =>
        new()
        {
            Id = id,
            MentorId = 5,
            Topic = "Kickoff",
            StartTimeUtc = start,
            DurationMinutes = 45,
            MeetingType = type,
            MeetingLink = link,
            Participants =
            [
                new SessionParticipant
                {
                    MenteeId = 20,
                    Mentee = new User { Id = 20, FirstName = "Yash", LastName = "Gupta", Email = "y@ex.com" }
                }
            ]
        };
}
