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
public class MentorSessionServiceTests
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
        _sessions.Setup(x => x.AddAsync(It.IsAny<Session>(), It.IsAny<bool>()))
            .ReturnsAsync((Session s, bool _) =>
            {
                s.Id = 42;
                return s;
            });
        _sessions.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);
        _notifications.Setup(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _mentorships.Setup(x => x.GetActiveMentorshipAsync(5, 20))
            .ReturnsAsync(new Mentorship { MentorUserId = 5, MenteeUserId = 20, Status = MentorshipStatus.Active });
    }

    [Test]
    public async Task Create_Online_SucceedsAndNotifies()
    {
        var start = DateTime.UtcNow.AddHours(2);
        _sessions.Setup(x => x.GetMentorSessionsOverlappingAsync(5, start, start.AddMinutes(30)))
            .ReturnsAsync([]);
        _sessions.Setup(x => x.GetByIdForMentorAsync(42, 5))
            .ReturnsAsync(LoadedSession(42, start, MeetingType.Online, "https://meet.example/a"));

        var result = await _service.CreateSessionAsync(5, ValidOnline(start));

        Assert.That(result.Id, Is.EqualTo(42));
        Assert.That(result.MeetingType, Is.EqualTo("Online"));
        _notifications.Verify(
            x => x.AddAsync(It.Is<Notification>(n => n.UserId == 20), false),
            Times.Once);
    }

    [Test]
    public async Task Create_Offline_SucceedsWithoutLink()
    {
        var start = DateTime.UtcNow.AddHours(2);
        _sessions.Setup(x => x.GetMentorSessionsOverlappingAsync(5, start, start.AddMinutes(30)))
            .ReturnsAsync([]);
        _sessions.Setup(x => x.GetByIdForMentorAsync(42, 5))
            .ReturnsAsync(LoadedSession(42, start, MeetingType.Offline, null));

        var result = await _service.CreateSessionAsync(5, new CreateMentorSessionRequestDto
        {
            Topic = "Offline Chat",
            StartTimeUtc = start,
            DurationMinutes = 30,
            MeetingType = "Offline",
            MeetingLink = null,
            MenteeUserIds = [20]
        });

        Assert.That(result.MeetingType, Is.EqualTo("Offline"));
        Assert.That(result.MeetingLink, Is.Null);
    }

    [Test]
    public void Create_EmptyTopic_Throws()
    {
        var request = ValidOnline(DateTime.UtcNow.AddHours(1));
        request.Topic = " ";
        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.CreateSessionAsync(5, request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionTopicRequiredMessage));
    }

    [Test]
    public void Create_PastStart_Throws()
    {
        var request = ValidOnline(DateTime.UtcNow.AddMinutes(-5));
        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.CreateSessionAsync(5, request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionStartMustBeFutureMessage));
    }

    [Test]
    public void Create_OnlineWithoutHttps_Throws()
    {
        var request = ValidOnline(DateTime.UtcNow.AddHours(1));
        request.MeetingLink = "http://insecure.example";
        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.CreateSessionAsync(5, request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionOnlineLinkRequiredMessage));
    }

    [Test]
    public void Create_OfflineWithLink_Throws()
    {
        var request = ValidOnline(DateTime.UtcNow.AddHours(1));
        request.MeetingType = "Offline";
        request.MeetingLink = "https://meet.example/x";
        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.CreateSessionAsync(5, request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionOfflineMustNotHaveLinkMessage));
    }

    [Test]
    public void Create_NoMentees_Throws()
    {
        var request = ValidOnline(DateTime.UtcNow.AddHours(1));
        request.MenteeUserIds = [];
        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.CreateSessionAsync(5, request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionMenteesRequiredMessage));
    }

    [Test]
    public void Create_DuplicateMentees_Throws()
    {
        var request = ValidOnline(DateTime.UtcNow.AddHours(1));
        request.MenteeUserIds = [20, 20];
        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.CreateSessionAsync(5, request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionMenteeDuplicateMessage));
    }

    [Test]
    public void Create_OtherMentorsMentee_Throws()
    {
        _mentorships.Setup(x => x.GetActiveMentorshipAsync(5, 99)).ReturnsAsync((Mentorship?)null);
        var request = ValidOnline(DateTime.UtcNow.AddHours(1));
        request.MenteeUserIds = [99];
        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.CreateSessionAsync(5, request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionMenteeNotAcceptedMessage));
    }

    [Test]
    public void Create_Overlap_ThrowsConflict()
    {
        var start = DateTime.UtcNow.AddHours(3);
        _sessions.Setup(x => x.GetMentorSessionsOverlappingAsync(5, start, start.AddMinutes(30)))
            .ReturnsAsync([new Session { Id = 7 }]);

        var ex = Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateSessionAsync(5, ValidOnline(start)));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionTimeConflictMessage));
        _sessions.Verify(x => x.AddAsync(It.IsAny<Session>(), It.IsAny<bool>()), Times.Never);
        _notifications.Verify(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public void Create_SimultaneousSecondRequest_ThrowsConflict()
    {
        var start = DateTime.UtcNow.AddHours(4);
        var call = 0;
        _sessions.Setup(x => x.GetMentorSessionsOverlappingAsync(5, start, start.AddMinutes(30)))
            .ReturnsAsync(() =>
            {
                call++;
                return call == 1 ? [] : [new Session { Id = 9 }];
            });
        _sessions.Setup(x => x.GetByIdForMentorAsync(42, 5))
            .ReturnsAsync(LoadedSession(42, start, MeetingType.Online, "https://meet.example/a"));

        Assert.DoesNotThrowAsync(() => _service.CreateSessionAsync(5, ValidOnline(start)));
        var ex = Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateSessionAsync(5, ValidOnline(start)));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionTimeConflictMessage));
    }

    [Test]
    public void Create_WrongRole_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(8)).ReturnsAsync(new User
        {
            Id = 8,
            UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMenteeName } }]
        });
        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.CreateSessionAsync(8, ValidOnline(DateTime.UtcNow.AddHours(1))));
    }

    private static CreateMentorSessionRequestDto ValidOnline(DateTime start) =>
        new()
        {
            Topic = "Kickoff",
            StartTimeUtc = start,
            DurationMinutes = 30,
            MeetingType = "Online",
            MeetingLink = "https://meet.example/a",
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

    private static Session LoadedSession(int id, DateTime start, MeetingType type, string? link) =>
        new()
        {
            Id = id,
            MentorId = 5,
            Topic = "Kickoff",
            StartTimeUtc = start,
            DurationMinutes = 30,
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
