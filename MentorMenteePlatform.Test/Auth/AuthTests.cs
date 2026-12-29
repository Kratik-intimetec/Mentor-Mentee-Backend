using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using MentorMenteePlatform.Infrastructure.Repositories;
using MentorMenteePlatform.Infrastructure.Services;
using MentorMenteePlatform.Test.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Newtonsoft.Json;

namespace MentorMenteePlatform.Test.Auth;

[TestFixture]
public class AuthTests : ServicesTestBase
{
    private AuthController _authController = null!;
    private Mock<IAuthService> _authServiceMock = null!;
    private Mock<IUserRepository> _userRepositoryMock = null!;
    private AuthService _authService = null!;
    private readonly IAppStrings _appStrings = new AppStrings();

    private LoginRequestDto _loginRequest = null!;
    private LoginRequestDto _invalidEmailLoginRequest = null!;
    private LoginRequestDto _unknownEmailLoginRequest = null!;
    private User _userWithValidHash = null!;
    private User _userWithMalformedHash = null!;

    [SetUp]
    public void InitializeChild()
    {
        _authServiceMock = new Mock<IAuthService>();
        _userRepositoryMock = new Mock<IUserRepository>();

        var httpContext = new DefaultHttpContext { User = UserPrincipal };
        _authController = new AuthController(_authServiceMock.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        _authService = AuthServiceFactory.Create(_userRepositoryMock.Object);

        _loginRequest = JsonConvert.DeserializeObject<LoginRequestDto>(DataDictionary["LoginRequest"].ToString()!)!;
        _invalidEmailLoginRequest = JsonConvert.DeserializeObject<LoginRequestDto>(DataDictionary["InvalidEmailLoginRequest"].ToString()!)!;
        _unknownEmailLoginRequest = JsonConvert.DeserializeObject<LoginRequestDto>(DataDictionary["UnknownEmailLoginRequest"].ToString()!)!;

        _userWithValidHash = new User
        {
            Id = UserId,
            Email = DataDictionary["Email"].ToString()!,
            FirstName = DataDictionary["FirstName"].ToString()!,
            LastName = DataDictionary["LastName"].ToString()!,
            Skills = string.Empty,
            Status = Domain.Enums.UserStatus.Active,
            CreatedAtUtc = DateTime.UtcNow,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(DataDictionary["Password"].ToString()!),
            UserRoles =
            [
                new UserRole
                {
                    Role = new Role { Id = 1, Name = AppStrings.RoleMenteeName }
                }
            ]
        };

        _userWithMalformedHash = new User
        {
            Id = 2,
            Email = DataDictionary["MalformedHashEmail"].ToString()!,
            FirstName = "Bad",
            LastName = "Hash",
            Skills = string.Empty,
            PasswordHash = "not-a-valid-bcrypt-hash"
        };
    }

    #region Controller Tests

    [Test]
    public async Task Login_Success_ReturnsOkWithProfileAndToken()
    {
        var successResponse = LoginResult.Succeeded(new LoginResponseDto
        {
            UserId = UserId,
            Email = _loginRequest.Email,
            FullName = DataDictionary["FullName"].ToString()!,
            Role = AppStrings.RoleMenteeName,
            Token = "jwt-token-value"
        });

        _authServiceMock.Setup(x => x.LoginAsync(It.IsAny<LoginRequestDto>())).ReturnsAsync(successResponse);

        var actionResult = await _authController.Login(_loginRequest);
        var result = actionResult.Result as OkObjectResult;

        Assert.That(result, Is.Not.Null);
        var response = result!.Value as LoginResponseDto;
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Token, Is.EqualTo("jwt-token-value"));
        Assert.That(response.Email, Is.EqualTo(_loginRequest.Email));
    }

    [Test]
    public async Task Login_Failure_ReturnsUnauthorized()
    {
        _authServiceMock
            .Setup(x => x.LoginAsync(It.IsAny<LoginRequestDto>()))
            .ReturnsAsync(LoginResult.Failed(InvalidCredentialsMessage));

        var actionResult = await _authController.Login(_loginRequest);
        var result = actionResult.Result as UnauthorizedObjectResult;

        Assert.That(result, Is.Not.Null);
        var response = result!.Value as LoginErrorResponseDto;
        Assert.That(response!.Message, Is.EqualTo(InvalidCredentialsMessage));
    }

    [Test]
    public void LoginRequest_InvalidEmailFormat_FailsDataAnnotationValidation()
    {
        var validationResults = new List<ValidationResult>();
        var context = new ValidationContext(_invalidEmailLoginRequest);

        var isValid = Validator.TryValidateObject(_invalidEmailLoginRequest, context, validationResults, true);

        Assert.That(isValid, Is.False);
        Assert.That(
            validationResults.Select(r => r.ErrorMessage),
            Has.Some.Contains("valid email").Or.Contains(AppStrings.InvalidEmailMessage));
    }

    [Test]
    public void GetCurrentUser_WithValidPrincipal_ReturnsProfile()
    {
        var actionResult = _authController.GetCurrentUser();
        var result = actionResult.Result as OkObjectResult;

        var profile = result!.Value as UserProfileDto;
        Assert.That(profile!.UserId, Is.EqualTo(UserId));
        Assert.That(profile.Email, Is.EqualTo(DataDictionary["Email"].ToString()));
        Assert.That(profile.FullName, Is.EqualTo(DataDictionary["FullName"].ToString()));
    }

    [Test]
    public void GetCurrentUser_WhenUserIdClaimMissing_ReturnsUnauthorized()
    {
        _authController.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) }
        };

        var actionResult = _authController.GetCurrentUser();
        Assert.That(actionResult.Result, Is.InstanceOf<UnauthorizedResult>());
    }

    #endregion

    #region AuthService Direct Tests

    [Test]
    public async Task AuthService_LoginAsync_Succeeds_WhenStoredAndRequestEmailsDifferByCaseAndWhitespace()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        await using var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var passwordHasher = new BcryptPasswordHasher();
        var menteeRole = new Role { Name = AppStrings.RoleMenteeName };
        context.Roles.Add(menteeRole);
        await context.SaveChangesAsync();

        var user = new User
        {
            Email = "  Test.User@Example.com  ",
            FirstName = DataDictionary["FirstName"].ToString()!,
            LastName = DataDictionary["LastName"].ToString()!,
            Skills = string.Empty,
            Status = Domain.Enums.UserStatus.Active,
            CreatedAtUtc = DateTime.UtcNow,
            PasswordHash = passwordHasher.Hash(DataDictionary["Password"].ToString()!)
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = menteeRole.Id });
        await context.SaveChangesAsync();

        var authService = AuthServiceFactory.Create(new UserRepository(context), passwordHasher);

        var result = await authService.LoginAsync(new LoginRequestDto
        {
            Email = "  TEST.USER@EXAMPLE.COM  ",
            Password = DataDictionary["Password"].ToString()!
        });

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Success!.Email, Is.EqualTo("test.user@example.com"));
        Assert.That(result.Success.Role, Is.EqualTo(AppStrings.RoleMenteeName));
    }

    [Test]
    public async Task AuthService_LoginAsync_Success_ReturnsProfileAndToken()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email))
            .ReturnsAsync(_userWithValidHash);

        var response = await _authService.LoginAsync(_loginRequest);

        Assert.That(response.Error, Is.Null);
        Assert.That(response.Success!.UserId, Is.EqualTo(UserId));
        Assert.That(response.Success.Email, Is.EqualTo(_userWithValidHash.Email));
        Assert.That(response.Success.FullName, Is.EqualTo(DataDictionary["FullName"].ToString()));
        Assert.That(response.Success.Token, Is.Not.Null.And.Not.Empty);
        Assert.That(response.Success.TokenPurpose, Is.EqualTo("access"));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.Success.Token);
        Assert.That(jwt.Claims.Any(c => c.Type == ClaimTypes.Email && c.Value == _userWithValidHash.Email), Is.True);
        Assert.That(jwt.Claims.Any(c => c.Type == ClaimTypes.Role && c.Value == AppStrings.RoleMenteeName), Is.True);
    }

    [Test]
    public async Task AuthService_LoginAsync_PendingQuizMentor_ReturnsQuizToken()
    {
        _userWithValidHash.Status = Domain.Enums.UserStatus.PendingQuiz;
        _userWithValidHash.UserRoles =
        [
            new UserRole { Role = new Role { Id = 2, Name = AppStrings.RoleMentorName } }
        ];
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email))
            .ReturnsAsync(_userWithValidHash);

        var response = await _authService.LoginAsync(_loginRequest);

        Assert.That(response.Success, Is.Not.Null);
        Assert.That(response.Success!.TokenPurpose, Is.EqualTo(TokenPurposes.Quiz));
        Assert.That(response.Success.Token, Is.Not.Null.And.Not.Empty);
        Assert.That(response.Error, Is.Null);
    }

    [Test]
    public async Task AuthService_LoginAsync_FailedMentor_IsBlocked()
    {
        _userWithValidHash.Status = Domain.Enums.UserStatus.Failed;
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email))
            .ReturnsAsync(_userWithValidHash);

        var response = await _authService.LoginAsync(_loginRequest);

        Assert.That(response.Success, Is.Null);
        Assert.That(response.Error!.Message, Is.EqualTo(_appStrings.AccountNotActive));
    }

    [Test]
    public async Task AuthService_LoginAsync_UnknownEmail_ReturnsGenericFailure()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_unknownEmailLoginRequest.Email))
            .ReturnsAsync((User?)null);

        var response = await _authService.LoginAsync(_unknownEmailLoginRequest);

        Assert.That(response.Success, Is.Null);
        Assert.That(response.Error!.Message, Is.EqualTo(_appStrings.InvalidCredentials));
    }

    [Test]
    public async Task AuthService_LoginAsync_UnknownEmail_StillVerifiesPasswordAgainstDummyHash()
    {
        var hasherMock = new Mock<IPasswordHasher>();
        const string dummyHash = "$2a$11$timing.safe.dummy.hash.value.here.ok";
        hasherMock.SetupGet(x => x.TimingSafeDummyHash).Returns(dummyHash);
        hasherMock.Setup(x => x.Verify(It.IsAny<string>(), dummyHash)).Returns(false);

        var authService = AuthServiceFactory.Create(_userRepositoryMock.Object, hasherMock.Object);

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_unknownEmailLoginRequest.Email))
            .ReturnsAsync((User?)null);

        await authService.LoginAsync(_unknownEmailLoginRequest);

        hasherMock.Verify(x => x.Verify(_unknownEmailLoginRequest.Password, dummyHash), Times.Once);
    }

    [Test]
    public async Task AuthService_LoginAsync_WrongPassword_ReturnsSameMessageAsUnknownEmail()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_unknownEmailLoginRequest.Email))
            .ReturnsAsync((User?)null);
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email))
            .ReturnsAsync(_userWithValidHash);

        var unknownResponse = await _authService.LoginAsync(_unknownEmailLoginRequest);
        var wrongPasswordResponse = await _authService.LoginAsync(new LoginRequestDto
        {
            Email = _loginRequest.Email,
            Password = "WrongPassword!"
        });

        Assert.That(wrongPasswordResponse.Error!.Message, Is.EqualTo(_appStrings.InvalidCredentials));
        Assert.That(wrongPasswordResponse.Error.Message, Is.EqualTo(unknownResponse.Error!.Message));
    }

    [Test]
    public void BcryptPasswordHasher_Verify_ReturnsFalse_WhenStoredHashIsMalformed()
    {
        var hasher = new BcryptPasswordHasher();
        Assert.That(hasher.Verify(DataDictionary["Password"].ToString()!, "not-a-valid-bcrypt-hash"), Is.False);
    }

    [Test]
    public async Task AuthService_LoginAsync_MalformedStoredPasswordHash_ReturnsFailureWithoutThrowing()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_userWithMalformedHash.Email))
            .ReturnsAsync(_userWithMalformedHash);

        var response = await _authService.LoginAsync(new LoginRequestDto
        {
            Email = _userWithMalformedHash.Email,
            Password = DataDictionary["Password"].ToString()!
        });

        Assert.That(response.Error!.Message, Is.EqualTo(_appStrings.InvalidCredentials));
    }

    [Test]
    public async Task AuthService_LoginAsync_TokenClaimsMatchUser_AcceptsGetCurrentUserMapping()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email))
            .ReturnsAsync(_userWithValidHash);

        var loginResponse = await _authService.LoginAsync(_loginRequest);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(loginResponse.Success!.Token);

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value),
            new Claim(ClaimTypes.Email, jwt.Claims.First(c => c.Type == ClaimTypes.Email).Value),
            new Claim(ClaimTypes.Name, jwt.Claims.First(c => c.Type == ClaimTypes.Name).Value)
        ],
        authenticationType: "Test");

        _authController.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };

        var profile = (_authController.GetCurrentUser().Result as OkObjectResult)!.Value as UserProfileDto;
        Assert.That(profile!.UserId, Is.EqualTo(UserId));
        Assert.That(profile.Email, Is.EqualTo(_userWithValidHash.Email));
    }

    #endregion
}
