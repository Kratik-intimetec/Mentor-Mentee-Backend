using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Moq;

namespace MentorMenteePlatform.Test.Mentee;

[TestFixture]
public class MenteeDashboardServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _users = null!;
    private Mock<IMentorshipRepository> _mentorships = null!;
    private MenteeDashboardService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _mentorships = new Mock<IMentorshipRepository>();
        _service = new MenteeDashboardService(_users.Object, _mentorships.Object, _appStrings);
    }

    [Test]
    public async Task GetSummaryAsync_EmptyState_ReturnsZeroAndNullMentor()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _mentorships.Setup(x => x.CountUpcomingSessionsForMenteeAsync(10, It.IsAny<DateTime>()))
            .ReturnsAsync(0);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync((Mentorship?)null);

        var summary = await _service.GetSummaryAsync(10);

        Assert.That(summary.Name, Is.EqualTo("Yash Mentee"));
        Assert.That(summary.Role, Is.EqualTo(AppStrings.RoleMenteeName));
        Assert.That(summary.UpcomingSessionCount, Is.EqualTo(0));
        Assert.That(summary.CurrentMentorName, Is.Null);
    }

    [Test]
    public async Task GetSummaryAsync_Populated_ReturnsCountAndLatestActiveMentor()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _mentorships.Setup(x => x.CountUpcomingSessionsForMenteeAsync(10, It.IsAny<DateTime>()))
            .ReturnsAsync(2);
        _mentorships.Setup(x => x.GetLatestActiveForMenteeAsync(10)).ReturnsAsync(new Mentorship
        {
            Mentor = new User { FirstName = "Sarah", LastName = "Miller" }
        });

        var summary = await _service.GetSummaryAsync(10);

        Assert.That(summary.UpcomingSessionCount, Is.EqualTo(2));
        Assert.That(summary.CurrentMentorName, Is.EqualTo("Sarah Miller"));
    }

    [Test]
    public async Task GetRecommendedMentorsAsync_MatchesAndExcludesInactiveAndNonMatching()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python, Java"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "Ada", "Lovelace", "Python", 8),
            Mentor(2, "No", "Match", "Go", 6),
            Mentor(10, "Self", "Same", "Python", 7)
        ]);

        var mentors = await _service.GetRecommendedMentorsAsync(10);

        Assert.That(mentors, Has.Count.EqualTo(1));
        Assert.That(mentors[0].Name, Is.EqualTo("Ada Lovelace"));
        Assert.That(mentors[0].YearsOfExperience, Is.EqualTo(8));
        Assert.That(mentors[0].Skills, Does.Contain("Python"));
        Assert.That(mentors[0].Rating, Is.EqualTo(AppStrings.DefaultMentorRating));
    }

    [Test]
    public async Task GetRecommendedMentorsAsync_CaseInsensitiveSkillOverlap()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "python"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "Case", "Match", "PYTHON", 5)
        ]);

        var mentors = await _service.GetRecommendedMentorsAsync(10);

        Assert.That(mentors, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task GetRecommendedMentorsAsync_OrdersByMatchCountAndLimitsToThree()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python, Java"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "One", "Match", "Python", 5),
            Mentor(2, "Two", "Match", "Python, Java", 6),
            Mentor(3, "Three", "Match", "Java", 7),
            Mentor(4, "Four", "Match", "  Python ", 8)
        ]);

        var mentors = await _service.GetRecommendedMentorsAsync(10);

        Assert.That(mentors, Has.Count.EqualTo(3));
        Assert.That(mentors[0].Name, Is.EqualTo("Two Match"));
    }

    [Test]
    public async Task GetRecommendedMentorsAsync_NoMatches_ReturnsOneRandomActiveMentor()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Rust"));
        _users.Setup(x => x.GetActiveMentorsAsync(AppStrings.RoleMentorName)).ReturnsAsync(
        [
            Mentor(1, "Ada", "Lovelace", "Python", 8),
            Mentor(2, "Grace", "Hopper", "Go", 6)
        ]);
        _service = new MenteeDashboardService(
            _users.Object,
            _mentorships.Object,
            _appStrings,
            _ => 1);

        var mentors = await _service.GetRecommendedMentorsAsync(10);

        Assert.That(mentors, Has.Count.EqualTo(1));
        Assert.That(mentors[0].Name, Is.EqualTo("Grace Hopper"));
        Assert.That(mentors[0].Rating, Is.EqualTo(3));
    }

    [Test]
    public async Task GetUpcomingSessionsAsync_ReturnsOnlyMappedSessions()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _mentorships.Setup(x => x.GetUpcomingSessionsForMenteeAsync(10, It.IsAny<DateTime>()))
            .ReturnsAsync(
            [
                new MentorshipSession
                {
                    Id = 5,
                    Title = "Mentorship Session",
                    StartsAtUtc = DateTime.UtcNow.AddHours(2),
                    DurationMinutes = 30,
                    MeetingLink = " https://meet.example/1 ",
                    Mentorship = new Mentorship
                    {
                        Mentor = new User { FirstName = "Sarah", LastName = "Miller" }
                    }
                }
            ]);

        var sessions = await _service.GetUpcomingSessionsAsync(10);

        Assert.That(sessions, Has.Count.EqualTo(1));
        Assert.That(sessions[0].MentorName, Is.EqualTo("Sarah Miller"));
        Assert.That(sessions[0].MeetingLink, Is.EqualTo("https://meet.example/1"));
    }

    [Test]
    public void GetSummaryAsync_MissingUser_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(99)).ReturnsAsync((User?)null);

        Assert.ThrowsAsync<AppValidationException>(() => _service.GetSummaryAsync(99));
    }

    [Test]
    public void GetSummaryAsync_WrongRole_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(11)).ReturnsAsync(Mentor(11, "Mentor", "User", "Python", 6));

        Assert.ThrowsAsync<AppValidationException>(() => _service.GetSummaryAsync(11));
    }

    private static User Mentee(int id, string skills) => new()
    {
        Id = id,
        FirstName = "Yash",
        LastName = "Mentee",
        Email = "mentee@example.com",
        Skills = skills,
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMenteeName } }]
    };

    private static User Mentor(int id, string first, string last, string skills, int years) => new()
    {
        Id = id,
        FirstName = first,
        LastName = last,
        Skills = skills,
        YearsOfExperience = years,
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMentorName } }]
    };
}
