using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Moq;

namespace MentorMenteePlatform.Test.Mentee;

[TestFixture]
public class MenteeMentorshipServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _users = null!;
    private Mock<IMentorshipRepository> _mentorships = null!;
    private Mock<IMenteeRequestRepository> _requests = null!;
    private Mock<INotificationRepository> _notifications = null!;
    private Mock<IMentorRatingService> _ratings = null!;
    private MenteeMentorshipService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _mentorships = new Mock<IMentorshipRepository>();
        _requests = new Mock<IMenteeRequestRepository>();
        _notifications = new Mock<INotificationRepository>();
        _ratings = new Mock<IMentorRatingService>();
        _ratings
            .Setup(x => x.GetAverageRatingsAsync(It.IsAny<IReadOnlyList<int>>()))
            .ReturnsAsync((IReadOnlyList<int> ids) =>
                ids.ToDictionary(id => id, _ => (decimal)AppStrings.DefaultMentorRating));
        _service = new MenteeMentorshipService(
            _users.Object,
            _mentorships.Object,
            _requests.Object,
            _notifications.Object,
            _ratings.Object,
            _appStrings);

        _requests.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);
        _notifications.Setup(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
        _requests.Setup(x => x.AddAsync(It.IsAny<MenteeRequest>(), It.IsAny<bool>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task GetMentorsAsync_MatchingSkillsPreferred_WithDefaultRating()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "Ada", "Python", 8),
            Mentor(2, "NoMatch", "Go", 6)
        ]);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync((Mentorship?)null);
        _requests.Setup(x => x.GetPendingForMenteeAsync(10)).ReturnsAsync([]);

        var mentors = await _service.GetMentorsAsync(10);

        Assert.That(mentors, Has.Count.EqualTo(1));
        Assert.That(mentors[0].Name, Is.EqualTo("Ada Mentor"));
        Assert.That(mentors[0].Rating, Is.EqualTo(3.0m));
        Assert.That(mentors[0].CanSendRequest, Is.True);
        Assert.That(mentors[0].RequestState, Is.EqualTo(AppStrings.MentorRequestStateNone));
        _ratings.Verify(
            x => x.GetAverageRatingsAsync(It.Is<IReadOnlyList<int>>(ids => ids.SequenceEqual(new[] { 1 }))),
            Times.Once);
    }

    [Test]
    public async Task GetMentorsAsync_UsesSharedRatingServiceValue()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "Ada", "Python", 8)
        ]);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync((Mentorship?)null);
        _requests.Setup(x => x.GetPendingForMenteeAsync(10)).ReturnsAsync([]);
        _ratings
            .Setup(x => x.GetAverageRatingsAsync(It.IsAny<IReadOnlyList<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [1] = 4.5m });

        var mentors = await _service.GetMentorsAsync(10);

        Assert.That(mentors[0].Rating, Is.EqualTo(4.5m));
    }

    [Test]
    public async Task GetMentorsAsync_NoMatches_ReturnsAllActiveMentors()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Rust"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "Ada", "Python", 8),
            Mentor(2, "Grace", "Go", 6)
        ]);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync((Mentorship?)null);
        _requests.Setup(x => x.GetPendingForMenteeAsync(10)).ReturnsAsync([]);

        var mentors = await _service.GetMentorsAsync(10);

        Assert.That(mentors, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task GetMentorsAsync_PendingAndYourMentor_ButtonStates()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "Ada", "Python", 8),
            Mentor(2, "Grace", "Python", 6)
        ]);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10))
            .ReturnsAsync(new Mentorship { MentorUserId = 1, MenteeUserId = 10 });
        _requests.Setup(x => x.GetPendingForMenteeAsync(10)).ReturnsAsync(
        [
            new MenteeRequest { MentorUserId = 2, MenteeUserId = 10, Status = MenteeRequestStatus.Pending }
        ]);

        var mentors = await _service.GetMentorsAsync(10);

        Assert.That(mentors.Single(m => m.UserId == 1).RequestState, Is.EqualTo(AppStrings.MentorRequestStateYourMentor));
        Assert.That(mentors.Single(m => m.UserId == 1).CanSendRequest, Is.False);
        Assert.That(mentors.Single(m => m.UserId == 2).CanSendRequest, Is.False);
    }

    [Test]
    public async Task CreateRequestAsync_Valid_PersistsAndNotifiesMentor()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(Mentor(1, "Ada", "Python", 8));
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync((Mentorship?)null);
        _requests.Setup(x => x.GetPendingPairAsync(10, 1)).ReturnsAsync((MenteeRequest?)null);

        var result = await _service.CreateRequestAsync(10, new CreateMentorshipRequestDto { MentorUserId = 1 });

        Assert.That(result.RequestState, Is.EqualTo(AppStrings.MentorRequestStatePending));
        _requests.Verify(
            x => x.AddAsync(
                It.Is<MenteeRequest>(r =>
                    r.MenteeUserId == 10
                    && r.MentorUserId == 1
                    && r.Status == MenteeRequestStatus.Pending),
                false),
            Times.Once);
        _notifications.Verify(
            x => x.AddAsync(It.Is<Notification>(n => n.UserId == 1 && n.Message.Contains("Yash")), false),
            Times.Once);
    }

    [Test]
    public void CreateRequestAsync_DuplicatePending_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(Mentor(1, "Ada", "Python", 8));
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync((Mentorship?)null);
        _requests.Setup(x => x.GetPendingPairAsync(10, 1))
            .ReturnsAsync(new MenteeRequest { Id = 3, Status = MenteeRequestStatus.Pending });

        var ex = Assert.ThrowsAsync<AppValidationException>(() =>
            _service.CreateRequestAsync(10, new CreateMentorshipRequestDto { MentorUserId = 1 }));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.MentorshipRequestDuplicateMessage));
    }

    [Test]
    public void CreateRequestAsync_AlreadyMatched_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10))
            .ReturnsAsync(new Mentorship { MentorUserId = 1, MenteeUserId = 10 });

        var ex = Assert.ThrowsAsync<AppValidationException>(() =>
            _service.CreateRequestAsync(10, new CreateMentorshipRequestDto { MentorUserId = 2 }));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.MentorshipAlreadyMatchedMessage));
    }

    [Test]
    public async Task CreateRequestAsync_AfterRejected_AllowsNewRequest()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(Mentor(1, "Ada", "Python", 8));
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync((Mentorship?)null);
        _requests.Setup(x => x.GetPendingPairAsync(10, 1)).ReturnsAsync((MenteeRequest?)null);

        var result = await _service.CreateRequestAsync(10, new CreateMentorshipRequestDto { MentorUserId = 1 });

        Assert.That(result.RequestState, Is.EqualTo(AppStrings.MentorRequestStatePending));
        _requests.Verify(
            x => x.AddAsync(It.Is<MenteeRequest>(r => r.MentorUserId == 1 && r.MenteeUserId == 10), false),
            Times.Once);
    }

    private static User Mentee(int id, string skills) => new()
    {
        Id = id,
        FirstName = "Yash",
        LastName = "Mentee",
        Skills = skills,
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMenteeName } }]
    };

    private static User Mentor(int id, string first, string skills, int years) => new()
    {
        Id = id,
        FirstName = first,
        LastName = "Mentor",
        Skills = skills,
        YearsOfExperience = years,
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMentorName } }]
    };
}
