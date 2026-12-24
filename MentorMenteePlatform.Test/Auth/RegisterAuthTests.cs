using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Test.Helpers;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace MentorMenteePlatform.Test.Auth;

[TestFixture]
public class RegisterAuthTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _userRepository = null!;
    private Mock<IRoleRepository> _roleRepository = null!;
    private Mock<IMenteeSkillRepository> _skillRepository = null!;
    private Mock<IPasswordHasher> _passwordHasher = null!;

    [SetUp]
    public void SetUp()
    {
        _userRepository = new Mock<IUserRepository>();
        _roleRepository = new Mock<IRoleRepository>();
        _skillRepository = new Mock<IMenteeSkillRepository>();
        _passwordHasher = new Mock<IPasswordHasher>();

        _passwordHasher.Setup(x => x.Hash(It.IsAny<string>())).Returns("hashed-password");
        _roleRepository
            .Setup(x => x.GetByNameAsync(AppStrings.RoleMenteeName))
            .ReturnsAsync(new Role { Id = 2, Name = AppStrings.RoleMenteeName });
        _roleRepository
            .Setup(x => x.GetByNameAsync(AppStrings.RoleMentorName))
            .ReturnsAsync(new Role { Id = 1, Name = AppStrings.RoleMentorName });
    }

    private Application.Services.AuthService CreateService() =>
        AuthServiceFactory.Create(
            _userRepository.Object,
            _passwordHasher.Object,
            _roleRepository.Object,
            _skillRepository.Object,
            _appStrings);

    private static RegisterRequestDto ValidMenteeRequest(params int[] skillIds) =>
        new()
        {
            Name = "Test User",
            Email = "new.user@example.com",
            Password = "Password123!",
            Role = AppStrings.RoleMenteeName,
            SkillIds = skillIds.ToList()
        };

    [Test]
    public async Task RegisterAsync_MenteeWithTwoSkills_ReturnsJwtAndPersistsUser()
    {
        var skills = new List<MenteeSkill>
        {
            new() { Id = 1, Name = "Python" },
            new() { Id = 2, Name = "Java" }
        };
        _skillRepository.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>())).ReturnsAsync(skills);
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _userRepository
            .Setup(x => x.CreateWithRoleAsync(It.IsAny<User>(), 2))
            .ReturnsAsync((User user, int _) =>
            {
                user.Id = 10;
                return user;
            });

        var response = await CreateService().RegisterAsync(ValidMenteeRequest(1, 2));

        Assert.That(response.UserId, Is.EqualTo(10));
        Assert.That(response.Email, Is.EqualTo("new.user@example.com"));
        Assert.That(response.FullName, Is.EqualTo("Test User"));
        Assert.That(response.Role, Is.EqualTo(AppStrings.RoleMenteeName));
        Assert.That(response.Token, Is.Not.Null.And.Not.Empty);
        _userRepository.Verify(
            x => x.CreateWithRoleAsync(
                It.Is<User>(u => u.Skills == "Python, Java" && u.PasswordHash == "hashed-password"),
                2),
            Times.Once);
        _passwordHasher.Verify(x => x.Hash("Password123!"), Times.Once);
    }

    [Test]
    public async Task RegisterAsync_MentorWithoutSkills_Succeeds()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _userRepository
            .Setup(x => x.CreateWithRoleAsync(It.IsAny<User>(), 1))
            .ReturnsAsync((User user, int _) =>
            {
                user.Id = 11;
                return user;
            });

        var response = await CreateService().RegisterAsync(new RegisterRequestDto
        {
            Name = "Mentor Person",
            Email = "mentor@example.com",
            Password = "Password123!",
            Role = AppStrings.RoleMentorName,
            SkillIds = []
        });

        Assert.That(response.Role, Is.EqualTo(AppStrings.RoleMentorName));
        Assert.That(response.Token, Is.Not.Empty);
    }

    [Test]
    public void RegisterAsync_DuplicateEmail_ThrowsConflict()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(true);
        _skillRepository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 1, Name = "Python" }]);

        var ex = Assert.ThrowsAsync<ConflictException>(
            () => CreateService().RegisterAsync(ValidMenteeRequest(1)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.EmailAlreadyRegistered));
        _userRepository.Verify(x => x.CreateWithRoleAsync(It.IsAny<User>(), It.IsAny<int>()), Times.Never);
    }

    [Test]
    public void RegisterAsync_InvalidRole_ThrowsValidation()
    {
        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(new RegisterRequestDto
            {
                Name = "Test User",
                Email = "a@b.com",
                Password = "x",
                Role = "Admin",
                SkillIds = [1]
            }));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.InvalidRole));
    }

    [Test]
    public void RegisterAsync_MenteeWithZeroSkills_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMenteeRequest()));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.MenteeSkillsRequired));
    }

    [Test]
    public void RegisterAsync_MenteeWithThreeSkills_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMenteeRequest(1, 2, 3)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.MenteeSkillsTooMany));
    }

    [Test]
    public void RegisterAsync_DuplicateSkillIds_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMenteeRequest(1, 1)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.DuplicateSkillIds));
    }

    [Test]
    public void RegisterAsync_UnknownSkillId_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _skillRepository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 1, Name = "Python" }]);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMenteeRequest(1, 99)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.UnknownSkillIds));
    }

    [Test]
    public void RegisterAsync_MentorWithSkills_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(new RegisterRequestDto
            {
                Name = "Mentor Person",
                Email = "mentor@example.com",
                Password = "Password123!",
                Role = AppStrings.RoleMentorName,
                SkillIds = [1]
            }));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.MentorMustNotHaveSkills));
    }

    [Test]
    public void RegisterAsync_SaveFailure_DoesNotSwallowException()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _skillRepository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 1, Name = "Python" }]);
        _userRepository
            .Setup(x => x.CreateWithRoleAsync(It.IsAny<User>(), It.IsAny<int>()))
            .ThrowsAsync(new InvalidOperationException("save failed"));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().RegisterAsync(ValidMenteeRequest(1)));
    }

    [Test]
    public async Task Register_Controller_DuplicateEmail_ReturnsConflict()
    {
        var authService = new Mock<IAuthService>();
        authService
            .Setup(x => x.RegisterAsync(It.IsAny<RegisterRequestDto>()))
            .ThrowsAsync(new ConflictException(_appStrings.EmailAlreadyRegistered));

        var controller = new AuthController(authService.Object);
        var result = await controller.Register(ValidMenteeRequest(1));

        Assert.That(result.Result, Is.InstanceOf<ConflictObjectResult>());
        var body = ((ConflictObjectResult)result.Result!).Value as LoginErrorResponseDto;
        Assert.That(body!.Message, Is.EqualTo(_appStrings.EmailAlreadyRegistered));
    }

    [Test]
    public async Task Register_Controller_ValidationError_ReturnsBadRequest()
    {
        var authService = new Mock<IAuthService>();
        authService
            .Setup(x => x.RegisterAsync(It.IsAny<RegisterRequestDto>()))
            .ThrowsAsync(new AppValidationException(_appStrings.InvalidRole));

        var controller = new AuthController(authService.Object);
        var result = await controller.Register(ValidMenteeRequest(1));

        Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task Register_Controller_Success_ReturnsOk()
    {
        var authService = new Mock<IAuthService>();
        authService
            .Setup(x => x.RegisterAsync(It.IsAny<RegisterRequestDto>()))
            .ReturnsAsync(new LoginResponseDto
            {
                UserId = 1,
                Email = "a@b.com",
                FullName = "A B",
                Role = AppStrings.RoleMenteeName,
                Token = "token"
            });

        var controller = new AuthController(authService.Object);
        var result = await controller.Register(ValidMenteeRequest(1));

        Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
    }
}
