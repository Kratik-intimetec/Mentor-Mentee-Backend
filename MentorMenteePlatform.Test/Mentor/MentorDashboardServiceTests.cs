using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Moq;

namespace MentorMenteePlatform.Test.Mentor;

[TestFixture]
public class MentorDashboardServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _users = null!;
    private Mock<IMentorshipRepository> _mentorships = null!;
    private Mock<ISessionRepository> _sessions = null!;
    private Mock<IMenteeRequestRepository> _requests = null!;
    private Mock<INotificationRepository> _notifications = null!;
    private Mock<IMentorRatingService> _ratings = null!;
    private MentorDashboardService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _mentorships = new Mock<IMentorshipRepository>();
        _sessions = new Mock<ISessionRepository>();
        _requests = new Mock<IMenteeRequestRepository>();
        _notifications = new Mock<INotificationRepository>();
        _ratings = new Mock<IMentorRatingService>();
        _ratings.Setup(x => x.GetAverageRatingAsync(It.IsAny<int>()))
            .ReturnsAsync((decimal)AppStrings.DefaultMentorRating);
        _service = new MentorDashboardService(
            _users.Object,
            _mentorships.Object,
            _sessions.Object,
            _requests.Object,
            _notifications.Object,
            _ratings.Object,
            _appStrings);

        _requests.Setup(x => x.CancelPendingForMenteeExceptAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
        _requests.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);
        _notifications.Setup(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(It.IsAny<int>()))
            .ReturnsAsync((Mentorship?)null);
    }

    [Test]
    public async Task GetSummaryAsync_Empty_ReturnsZerosAndDefaultRating()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _mentorships.Setup(x => x.CountActiveMentorshipsForMentorAsync(5)).ReturnsAsync(0);
        _sessions.Setup(x => x.CountForMentorInRangeAsync(5, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(0);
        _requests.Setup(x => x.CountPendingForMentorAsync(5)).ReturnsAsync(0);
        _ratings.Setup(x => x.GetAverageRatingAsync(5)).ReturnsAsync(3.0m);

        var summary = await _service.GetSummaryAsync(5, timeZoneOffsetMinutes: 330);

        Assert.That(summary.ActiveMenteeCount, Is.EqualTo(0));
        Assert.That(summary.SessionsThisWeekCount, Is.EqualTo(0));
        Assert.That(summary.PendingRequestCount, Is.EqualTo(0));
        Assert.That(summary.AverageRating, Is.EqualTo(3.0m));
        Assert.That(summary.Role, Is.EqualTo(AppStrings.RoleMentorName));
    }

    [Test]
    public async Task GetSummaryAsync_UsesSharedMentorRatingService()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _mentorships.Setup(x => x.CountActiveMentorshipsForMentorAsync(5)).ReturnsAsync(0);
        _sessions.Setup(x => x.CountForMentorInRangeAsync(5, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(0);
        _requests.Setup(x => x.CountPendingForMentorAsync(5)).ReturnsAsync(0);
        _ratings.Setup(x => x.GetAverageRatingAsync(5)).ReturnsAsync(4.5m);

        var summary = await _service.GetSummaryAsync(5, 0);

        Assert.That(summary.AverageRating, Is.EqualTo(4.5m));
        _ratings.Verify(x => x.GetAverageRatingAsync(5), Times.Once);
    }

    [Test]
    public async Task GetSummaryAsync_UsesWeekWindowForOffset()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _mentorships.Setup(x => x.CountActiveMentorshipsForMentorAsync(5)).ReturnsAsync(2);
        _requests.Setup(x => x.CountPendingForMentorAsync(5)).ReturnsAsync(1);
        DateTime capturedStart = default;
        DateTime capturedEnd = default;
        _sessions
            .Setup(x => x.CountForMentorInRangeAsync(5, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .Callback<int, DateTime, DateTime>((_, start, end) =>
            {
                capturedStart = start;
                capturedEnd = end;
            })
            .ReturnsAsync(3);

        await _service.GetSummaryAsync(5, timeZoneOffsetMinutes: 330);

        Assert.That(capturedEnd - capturedStart, Is.EqualTo(TimeSpan.FromDays(7)));
    }

    [Test]
    public async Task GetUpcomingSessionsAsync_ReturnsNextThree()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _sessions.Setup(x => x.GetUpcomingForMentorAsync(5, It.IsAny<DateTime>()))
            .ReturnsAsync(
            [
                ScheduledSession(1, "Yash", "Gupta", DateTime.UtcNow.AddHours(2), "https://meet/1"),
                ScheduledSession(2, "Ana", "S", DateTime.UtcNow.AddDays(1), null)
            ]);

        var sessions = await _service.GetUpcomingSessionsAsync(5);

        Assert.That(sessions, Has.Count.EqualTo(2));
        Assert.That(sessions[0].MenteeName, Is.EqualTo("Yash Gupta"));
        Assert.That(sessions[0].MeetingLink, Is.EqualTo("https://meet/1"));
        Assert.That(sessions[1].MeetingLink, Is.Null);
    }

    [Test]
    public async Task AcceptMenteeRequestAsync_CreatesMentorshipCancelsOthersAndNotifies()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        var request = new MenteeRequest
        {
            Id = 9,
            MentorUserId = 5,
            MenteeUserId = 20,
            Status = MenteeRequestStatus.Pending
        };
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync(request);
        _mentorships.Setup(x => x.GetActiveMentorshipAsync(5, 20)).ReturnsAsync((Mentorship?)null);
        _mentorships.Setup(x => x.CreateMentorshipAsync(It.IsAny<Mentorship>(), It.IsAny<bool>()))
            .ReturnsAsync((Mentorship m, bool _) => m);
        _requests.Setup(x => x.UpdateAsync(request, It.IsAny<bool>())).Returns(Task.CompletedTask);

        await _service.AcceptMenteeRequestAsync(5, 9);

        _mentorships.Verify(
            x => x.CreateMentorshipAsync(
                It.Is<Mentorship>(m =>
                    m.MentorUserId == 5 && m.MenteeUserId == 20 && m.Status == MentorshipStatus.Active),
                false),
            Times.Once);
        Assert.That(request.Status, Is.EqualTo(MenteeRequestStatus.Accepted));
        _requests.Verify(x => x.CancelPendingForMenteeExceptAsync(20, 9, false), Times.Once);
        _notifications.Verify(
            x => x.AddAsync(
                It.Is<Notification>(n => n.UserId == 20 && n.Message.Contains("Sarah Miller")),
                false),
            Times.Once);
        _requests.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task AcceptMenteeRequestAsync_SecondAccept_IsIdempotent()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync(new MenteeRequest
        {
            Id = 9,
            MentorUserId = 5,
            MenteeUserId = 20,
            Status = MenteeRequestStatus.Accepted
        });

        await _service.AcceptMenteeRequestAsync(5, 9);

        _mentorships.Verify(
            x => x.CreateMentorshipAsync(It.IsAny<Mentorship>(), It.IsAny<bool>()),
            Times.Never);
        _requests.Verify(x => x.UpdateAsync(It.IsAny<MenteeRequest>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task AcceptMenteeRequestAsync_ExistingActiveMentorship_DoesNotDuplicate()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        var request = new MenteeRequest
        {
            Id = 9,
            MentorUserId = 5,
            MenteeUserId = 20,
            Status = MenteeRequestStatus.Pending
        };
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync(request);
        _mentorships.Setup(x => x.GetActiveMentorshipAsync(5, 20))
            .ReturnsAsync(new Mentorship { Id = 1, MentorUserId = 5, MenteeUserId = 20 });
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(20))
            .ReturnsAsync(new Mentorship { Id = 1, MentorUserId = 5, MenteeUserId = 20 });
        _requests.Setup(x => x.UpdateAsync(request, It.IsAny<bool>())).Returns(Task.CompletedTask);

        await _service.AcceptMenteeRequestAsync(5, 9);

        _mentorships.Verify(
            x => x.CreateMentorshipAsync(It.IsAny<Mentorship>(), It.IsAny<bool>()),
            Times.Never);
        Assert.That(request.Status, Is.EqualTo(MenteeRequestStatus.Accepted));
    }

    [Test]
    public void AcceptMenteeRequestAsync_MenteeAlreadyMatchedElsewhere_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync(new MenteeRequest
        {
            Id = 9,
            MentorUserId = 5,
            MenteeUserId = 20,
            Status = MenteeRequestStatus.Pending
        });
        _mentorships.Setup(x => x.GetActiveMentorshipAsync(5, 20)).ReturnsAsync((Mentorship?)null);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(20))
            .ReturnsAsync(new Mentorship { MentorUserId = 99, MenteeUserId = 20 });

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.AcceptMenteeRequestAsync(5, 9));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.MentorshipAcceptConflictMessage));
    }

    [Test]
    public void AcceptMenteeRequestAsync_WrongMentor_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync((MenteeRequest?)null);

        Assert.ThrowsAsync<AppValidationException>(() => _service.AcceptMenteeRequestAsync(5, 9));
    }

    [Test]
    public async Task RejectMenteeRequestAsync_MarksRejectedAndNotifiesMentee()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        var request = new MenteeRequest
        {
            Id = 9,
            MentorUserId = 5,
            MenteeUserId = 20,
            Status = MenteeRequestStatus.Pending
        };
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync(request);
        _requests.Setup(x => x.UpdateAsync(request, It.IsAny<bool>())).Returns(Task.CompletedTask);

        await _service.RejectMenteeRequestAsync(5, 9);

        Assert.That(request.Status, Is.EqualTo(MenteeRequestStatus.Rejected));
        _notifications.Verify(
            x => x.AddAsync(
                It.Is<Notification>(n =>
                    n.UserId == 20
                    && n.Message.Contains("Sarah Miller")
                    && n.Message.Contains("rejected", StringComparison.OrdinalIgnoreCase)),
                false),
            Times.Once);
        _requests.Verify(x => x.SaveChangesAsync(), Times.Once);
        _mentorships.Verify(
            x => x.CreateMentorshipAsync(It.IsAny<Mentorship>(), It.IsAny<bool>()),
            Times.Never);
    }

    [Test]
    public async Task RejectMenteeRequestAsync_AlreadyRejected_IsIdempotent()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync(new MenteeRequest
        {
            Id = 9,
            MentorUserId = 5,
            MenteeUserId = 20,
            Status = MenteeRequestStatus.Rejected
        });

        await _service.RejectMenteeRequestAsync(5, 9);

        _requests.Verify(x => x.UpdateAsync(It.IsAny<MenteeRequest>(), It.IsAny<bool>()), Times.Never);
        _notifications.Verify(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public void RejectMenteeRequestAsync_AcceptedRequest_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync(new MenteeRequest
        {
            Id = 9,
            MentorUserId = 5,
            MenteeUserId = 20,
            Status = MenteeRequestStatus.Accepted
        });

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.RejectMenteeRequestAsync(5, 9));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.MenteeRequestNotPendingMessage));
    }

    [Test]
    public void RejectMenteeRequestAsync_WrongMentor_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _requests.Setup(x => x.GetByIdForMentorAsync(9, 5)).ReturnsAsync((MenteeRequest?)null);

        Assert.ThrowsAsync<AppValidationException>(() => _service.RejectMenteeRequestAsync(5, 9));
    }

    [Test]
    public async Task GetMenteesAsync_ReturnsActiveMentorships()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _mentorships.Setup(x => x.GetActiveMentorshipsForMentorAsync(5))
            .ReturnsAsync(
            [
                new Mentorship
                {
                    MentorUserId = 5,
                    MenteeUserId = 20,
                    Status = MentorshipStatus.Active,
                    Mentee = new User { Id = 20, FirstName = "Yash", LastName = "Gupta", Skills = "Python,C++" }
                }
            ]);

        var mentees = await _service.GetMenteesAsync(5);

        Assert.That(mentees, Has.Count.EqualTo(1));
        Assert.That(mentees[0].MenteeUserId, Is.EqualTo(20));
        Assert.That(mentees[0].Name, Is.EqualTo("Yash Gupta"));
        Assert.That(mentees[0].Skills, Is.EqualTo(new[] { "Python", "C++" }).AsCollection);
    }

    [Test]
    public async Task GetMenteesAsync_NoActiveMentorships_ReturnsEmpty()
    {
        _users.Setup(x => x.GetByIdAsync(5)).ReturnsAsync(Mentor(5));
        _mentorships.Setup(x => x.GetActiveMentorshipsForMentorAsync(5))
            .ReturnsAsync([]);

        var mentees = await _service.GetMenteesAsync(5);

        Assert.That(mentees, Is.Empty);
    }

    private static User Mentor(int id) => new()
    {
        Id = id,
        FirstName = "Sarah",
        LastName = "Miller",
        Email = "sarah@example.com",
        Skills = "Python",
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMentorName } }]
    };

    private static Session ScheduledSession(
        int id,
        string first,
        string last,
        DateTime starts,
        string? link) =>
        new()
        {
            Id = id,
            Topic = "Topic",
            StartTimeUtc = starts,
            DurationMinutes = 30,
            MeetingType = MeetingType.Online,
            MeetingLink = link,
            Participants =
            [
                new SessionParticipant
                {
                    MenteeId = id + 10,
                    Mentee = new User { FirstName = first, LastName = last, Email = $"{first}@ex.com" }
                }
            ]
        };
}
