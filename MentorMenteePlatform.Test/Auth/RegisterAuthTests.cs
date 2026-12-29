using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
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
    private Mock<IPendingCertificateStore> _pendingStore = null!;
    private Mock<IPasswordHasher> _passwordHasher = null!;

    [SetUp]
    public void SetUp()
    {
        _userRepository = new Mock<IUserRepository>();
        _roleRepository = new Mock<IRoleRepository>();
        _skillRepository = new Mock<IMenteeSkillRepository>();
        _pendingStore = new Mock<IPendingCertificateStore>();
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
            _pendingStore.Object,
            _appStrings);

    private const string ValidContactNumber = "9876543210";

    private static RegisterRequestDto ValidMenteeRequest(params int[] skillIds) =>
        new()
        {
            Name = "Test User",
            Email = "new.user@example.com",
            ContactNumber = ValidContactNumber,
            Password = "Password123!",
            Role = AppStrings.RoleMenteeName,
            SkillIds = skillIds.ToList()
        };

    private static RegisterRequestDto ValidMentorRequest(
        IEnumerable<string> skills,
        IEnumerable<Guid> uploadIds,
        int yearsOfExperience) =>
        new()
        {
            Name = "Mentor Person",
            Email = "mentor@example.com",
            ContactNumber = ValidContactNumber,
            Password = "Password123!",
            Role = AppStrings.RoleMentorName,
            Skills = skills.ToList(),
            CertificateUploadIds = uploadIds.ToList(),
            YearsOfExperience = yearsOfExperience
        };

    private PendingCertificateUpload SetupVerifiedUpload(Guid id, string skillName)
    {
        var pending = new PendingCertificateUpload
        {
            Id = id,
            SkillName = skillName,
            TempFilePath = Path.Combine(Path.GetTempPath(), $"{id:N}.pdf"),
            OriginalFileName = $"{skillName}.pdf",
            ContentType = "application/pdf",
            IsVerified = true,
            IsConsumed = false,
            CreatedAtUtc = DateTime.UtcNow
        };
        _pendingStore.Setup(x => x.Get(id)).Returns(pending);
        _pendingStore
            .Setup(x => x.PromoteToPermanentAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Path.Combine(Path.GetTempPath(), $"perm-{id:N}.pdf"));
        return pending;
    }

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
            .Setup(x => x.CreateWithRoleAsync(It.IsAny<User>(), 2, It.IsAny<IReadOnlyList<MentorCertificate>?>()))
            .ReturnsAsync((User user, int _, IReadOnlyList<MentorCertificate>? _) =>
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
                It.Is<User>(u =>
                    u.Skills == "Python, Java"
                    && u.PasswordHash == "hashed-password"
                    && u.ContactNumber == ValidContactNumber
                    && u.YearsOfExperience == null),
                2,
                null),
            Times.Once);
        _passwordHasher.Verify(x => x.Hash("Password123!"), Times.Once);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void RegisterAsync_EmptyContactNumber_ThrowsValidation(string? contactNumber)
    {
        var request = ValidMenteeRequest(1);
        request.ContactNumber = contactNumber!;
        _skillRepository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 1, Name = "Python" }]);

        var ex = Assert.ThrowsAsync<AppValidationException>(() => CreateService().RegisterAsync(request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.ContactNumberRequiredMessage));
    }

    [TestCase("123456789")]
    [TestCase("12345678901")]
    [TestCase("abcdefghij")]
    [TestCase("123 456789")]
    [TestCase("123-456-7890")]
    [TestCase("98765@3210")]
    public void RegisterAsync_InvalidContactNumber_ThrowsValidation(string contactNumber)
    {
        var request = ValidMenteeRequest(1);
        request.ContactNumber = contactNumber;
        _skillRepository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 1, Name = "Python" }]);

        var ex = Assert.ThrowsAsync<AppValidationException>(() => CreateService().RegisterAsync(request));
        Assert.That(ex!.Message, Is.EqualTo(AppStrings.InvalidContactNumberMessage));
    }

    [Test]
    public async Task RegisterAsync_MentorWithVerifiedCertificates_ReturnsQuizTokenAndPendingStatus()
    {
        var pythonId = Guid.NewGuid();
        var customId = Guid.NewGuid();
        SetupVerifiedUpload(pythonId, "Python");
        SetupVerifiedUpload(customId, "Kotlin");
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _userRepository
            .Setup(x => x.CreateWithRoleAsync(
                It.IsAny<User>(),
                1,
                It.IsAny<IReadOnlyList<MentorCertificate>?>()))
            .ReturnsAsync((User user, int _, IReadOnlyList<MentorCertificate>? _) =>
            {
                user.Id = 11;
                return user;
            });

        var response = await CreateService().RegisterAsync(
            ValidMentorRequest(["Python", "Kotlin"], [pythonId, customId], 6));

        Assert.That(response.Role, Is.EqualTo(AppStrings.RoleMentorName));
        Assert.That(response.Token, Is.Not.Empty);
        Assert.That(response.TokenPurpose, Is.EqualTo("quiz"));
        _userRepository.Verify(
            x => x.CreateWithRoleAsync(
                It.Is<User>(u =>
                    u.Skills == "Python, Kotlin"
                    && u.ContactNumber == ValidContactNumber
                    && u.YearsOfExperience == 6
                    && u.Status == Domain.Enums.UserStatus.PendingQuiz),
                1,
                It.Is<IReadOnlyList<MentorCertificate>?>(c => c != null && c.Count == 2)),
            Times.Once);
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
        _userRepository.Verify(
            x => x.CreateWithRoleAsync(
                It.IsAny<User>(),
                It.IsAny<int>(),
                It.IsAny<IReadOnlyList<MentorCertificate>?>()),
            Times.Never);
    }

    [Test]
    public void RegisterAsync_InvalidRole_ThrowsValidation()
    {
        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(new RegisterRequestDto
            {
                Name = "Test User",
                Email = "a@b.com",
                ContactNumber = ValidContactNumber,
                Password = "Password123!",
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

    [TestCase(4)]
    [TestCase(5)]
    public void RegisterAsync_MentorExperienceNotGreaterThanFive_ThrowsValidation(int years)
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(
                ValidMentorRequest(["Python"], [Guid.NewGuid()], years)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.MentorExperienceInvalid));
    }

    [Test]
    public void RegisterAsync_MentorWithNoSkills_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMentorRequest([], [], 6)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.MentorSkillsRequired));
    }

    [Test]
    public void RegisterAsync_MentorWithDuplicateSkills_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(
                ValidMentorRequest(["Python", " python "], [Guid.NewGuid(), Guid.NewGuid()], 6)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.DuplicateMentorSkills));
    }

    [Test]
    public void RegisterAsync_MentorMissingCertificate_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMentorRequest(["Python"], [], 6)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.MentorCertificatesRequired));
    }

    [Test]
    public void RegisterAsync_MentorUnverifiedUpload_ThrowsValidation()
    {
        var uploadId = Guid.NewGuid();
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _pendingStore.Setup(x => x.Get(uploadId)).Returns(new PendingCertificateUpload
        {
            Id = uploadId,
            SkillName = "Python",
            IsVerified = false,
            IsConsumed = false
        });

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMentorRequest(["Python"], [uploadId], 6)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.CertificateNotVerified));
    }

    [Test]
    public void RegisterAsync_MentorReusedUpload_ThrowsValidation()
    {
        var uploadId = Guid.NewGuid();
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _pendingStore.Setup(x => x.Get(uploadId)).Returns(new PendingCertificateUpload
        {
            Id = uploadId,
            SkillName = "Python",
            IsVerified = true,
            IsConsumed = true
        });

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMentorRequest(["Python"], [uploadId], 6)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.CertificateAlreadyUsed));
    }

    [Test]
    public void RegisterAsync_MentorInvalidUploadId_ThrowsValidation()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _pendingStore.Setup(x => x.Get(It.IsAny<Guid>())).Returns((PendingCertificateUpload?)null);

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMentorRequest(["Python"], [Guid.NewGuid()], 6)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.InvalidCertificateUpload));
    }

    [Test]
    public void RegisterAsync_MentorCertificateSkillMismatch_ThrowsValidation()
    {
        var uploadId = Guid.NewGuid();
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        SetupVerifiedUpload(uploadId, "Java");

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => CreateService().RegisterAsync(ValidMentorRequest(["Python"], [uploadId], 6)));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.CertificateSkillMismatch));
    }

    [Test]
    public void RegisterAsync_SaveFailure_DoesNotSwallowException()
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);
        _skillRepository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([new MenteeSkill { Id = 1, Name = "Python" }]);
        _userRepository
            .Setup(x => x.CreateWithRoleAsync(
                It.IsAny<User>(),
                It.IsAny<int>(),
                It.IsAny<IReadOnlyList<MentorCertificate>?>()))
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
