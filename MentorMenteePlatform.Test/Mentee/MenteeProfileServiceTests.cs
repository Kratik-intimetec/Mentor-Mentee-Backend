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
public class MenteeProfileServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _users = null!;
    private Mock<IMenteeSkillRepository> _skills = null!;
    private MenteeProfileService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _skills = new Mock<IMenteeSkillRepository>();
        _service = new MenteeProfileService(_users.Object, _skills.Object, _appStrings);

        _skills.Setup(x => x.GetAllAsync()).ReturnsAsync(
        [
            new MenteeSkill { Id = 1, Name = "Python" },
            new MenteeSkill { Id = 2, Name = "Java" },
            new MenteeSkill { Id = 3, Name = "C++" }
        ]);
    }

    [Test]
    public async Task GetProfileAsync_ReturnsSignupDetailsWithoutPassword()
    {
        var mentee = Mentee(10, "Python, Java");
        mentee.PasswordHash = "secret-hash";
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(mentee);

        var profile = await _service.GetProfileAsync(10);

        Assert.That(profile.Name, Is.EqualTo("Yash Mentee"));
        Assert.That(profile.Email, Is.EqualTo("mentee@example.com"));
        Assert.That(profile.ContactNumber, Is.EqualTo("9876543210"));
        Assert.That(profile.Skills.Select(s => s.Name).ToArray(), Is.EquivalentTo(new[] { "Python", "Java" }));
        Assert.That(profile.GetType().GetProperty("PasswordHash"), Is.Null);
    }

    [Test]
    public async Task GetProfileAsync_ExistingUserWithoutContactNumber_ReturnsNull()
    {
        var mentee = Mentee(10, "Python");
        mentee.ContactNumber = null;
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(mentee);

        var profile = await _service.GetProfileAsync(10);

        Assert.That(profile.ContactNumber, Is.Null);
    }

    [TestCase(new int[] { }, typeof(AppValidationException))]
    [TestCase(new[] { 1, 2, 3 }, typeof(AppValidationException))]
    public void UpdateSkillsAsync_InvalidCounts_Throw(int[] skillIds, Type _)
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));

        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.UpdateSkillsAsync(10, new UpdateMenteeSkillsRequestDto { SkillIds = skillIds.ToList() }));
    }

    [Test]
    public async Task UpdateSkillsAsync_OneSkill_Succeeds()
    {
        var mentee = Mentee(10, "Python");
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(mentee);
        _skills.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 2, Name = "Java" }]);

        var profile = await _service.UpdateSkillsAsync(
            10,
            new UpdateMenteeSkillsRequestDto { SkillIds = [2] });

        Assert.That(mentee.Skills, Is.EqualTo("Java"));
        Assert.That(profile.Skills, Has.Count.EqualTo(1));
        _users.Verify(x => x.UpdateAsync(mentee), Times.Once);
    }

    [Test]
    public async Task UpdateSkillsAsync_TwoSkills_Succeeds()
    {
        var mentee = Mentee(10, "Python");
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(mentee);
        _skills.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(
            [
                new MenteeSkill { Id = 1, Name = "Python" },
                new MenteeSkill { Id = 2, Name = "Java" }
            ]);

        var profile = await _service.UpdateSkillsAsync(
            10,
            new UpdateMenteeSkillsRequestDto { SkillIds = [1, 2] });

        Assert.That(profile.Skills, Has.Count.EqualTo(2));
    }

    [Test]
    public void UpdateSkillsAsync_DuplicateIds_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));

        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.UpdateSkillsAsync(10, new UpdateMenteeSkillsRequestDto { SkillIds = [1, 1] }));
    }

    [Test]
    public void UpdateSkillsAsync_UnknownIds_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(10)).ReturnsAsync(Mentee(10, "Python"));
        _skills.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 1, Name = "Python" }]);

        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.UpdateSkillsAsync(10, new UpdateMenteeSkillsRequestDto { SkillIds = [1, 99] }));
    }

    [Test]
    public void GetProfileAsync_WrongRole_Throws()
    {
        _users.Setup(x => x.GetByIdAsync(11)).ReturnsAsync(new User
        {
            Id = 11,
            FirstName = "Mentor",
            LastName = "User",
            UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMentorName } }]
        });

        Assert.ThrowsAsync<AppValidationException>(() => _service.GetProfileAsync(11));
    }

    private static User Mentee(int id, string skills) => new()
    {
        Id = id,
        FirstName = "Yash",
        LastName = "Mentee",
        Email = "mentee@example.com",
        ContactNumber = "9876543210",
        Skills = skills,
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMenteeName } }]
    };
}
