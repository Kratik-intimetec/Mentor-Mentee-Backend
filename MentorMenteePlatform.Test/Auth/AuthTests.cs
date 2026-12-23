using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using MentorMenteePlatform.Infrastructure.Repositories;
using MentorMenteePlatform.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using MentorMenteePlatform.Test.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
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

        _authService = new AuthService(
            _userRepositoryMock.Object,
            new BcryptPasswordHasher(),
            new JwtTokenGenerator(Options.Create(TestJwtSettings.Default)));

        _loginRequest = JsonConvert.DeserializeObject<LoginRequestDto>(DataDictionary["LoginRequest"].ToString()!)!;
        _invalidEmailLoginRequest = JsonConvert.DeserializeObject<LoginRequestDto>(DataDictionary["InvalidEmailLoginRequest"].ToString()!)!;
        _unknownEmailLoginRequest = JsonConvert.DeserializeObject<LoginRequestDto>(DataDictionary["UnknownEmailLoginRequest"].ToString()!)!;

        _userWithValidHash = new User
        {
            Id = UserId,
            Email = DataDictionary["Email"].ToString()!,
            FirstName = DataDictionary["FirstName"].ToString()!,
            LastName = DataDictionary["LastName"].ToString()!,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(DataDictionary["Password"].ToString()!)
        };

        _userWithMalformedHash = new User
        {
            Id = 2,
            Email = DataDictionary["MalformedHashEmail"].ToString()!,
            FirstName = "Bad",
            LastName = "Hash",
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
            Token = "jwt-token-value"
        });

        _authServiceMock.Setup(x => x.LoginAsync(It.IsAny<LoginRequestDto>())).ReturnsAsync(successResponse);

        var actionResult = await _authController.Login(_loginRequest);
        var result = actionResult.Result as OkObjectResult;

        var invoked = CollectInvokedMethodNames(_authServiceMock);
        Assert.That(invoked, Does.Contain(nameof(IAuthService.LoginAsync)));
        _authServiceMock.Verify(x => x.LoginAsync(It.IsAny<LoginRequestDto>()), Times.Once());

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

        _authServiceMock.Verify(x => x.LoginAsync(It.IsAny<LoginRequestDto>()), Times.Once());

        Assert.That(result, Is.Not.Null);
        var response = result!.Value as LoginErrorResponseDto;
        Assert.That(response, Is.Not.Null);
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
            Has.Some.Contains("valid email").Or.Contains("Please enter a valid email address."));
    }

    [Test]
    public void GetCurrentUser_WithValidPrincipal_ReturnsProfile()
    {
        var actionResult = _authController.GetCurrentUser();
        var result = actionResult.Result as OkObjectResult;

        Assert.That(result, Is.Not.Null);
        var profile = result!.Value as UserProfileDto;
        Assert.That(profile, Is.Not.Null);
        Assert.That(profile!.UserId, Is.EqualTo(UserId));
        Assert.That(profile.Email, Is.EqualTo(DataDictionary["Email"].ToString()));
        Assert.That(profile.FullName, Is.EqualTo(DataDictionary["FullName"].ToString()));
    }

    [Test]
    public void GetCurrentUser_WhenUserIdClaimMissing_ReturnsUnauthorized()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity())
        };
        _authController.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var actionResult = _authController.GetCurrentUser();
        var result = actionResult.Result as UnauthorizedResult;

        Assert.That(result, Is.Not.Null);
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
        context.Users.Add(new User
        {
            Email = "  Test.User@Example.com  ",
            FirstName = DataDictionary["FirstName"].ToString()!,
            LastName = DataDictionary["LastName"].ToString()!,
            PasswordHash = passwordHasher.Hash(DataDictionary["Password"].ToString()!)
        });
        await context.SaveChangesAsync();

        var repository = new UserRepository(context);
        var authService = new AuthService(
            repository,
            passwordHasher,
            new JwtTokenGenerator(Options.Create(TestJwtSettings.Default)));

        var result = await authService.LoginAsync(new LoginRequestDto
        {
            Email = "  TEST.USER@EXAMPLE.COM  ",
            Password = DataDictionary["Password"].ToString()!
        });

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Success, Is.Not.Null);
        Assert.That(result.Success!.Email, Is.EqualTo("test.user@example.com"));
    }

    [Test]
    public async Task AuthService_LoginAsync_Success_ReturnsProfileAndToken()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email))
            .ReturnsAsync(_userWithValidHash);

        var response = await _authService.LoginAsync(_loginRequest);

        var invoked = CollectInvokedMethodNames(_userRepositoryMock);
        Assert.That(invoked, Does.Contain(nameof(IUserRepository.GetByEmailAsync)));
        _userRepositoryMock.Verify(x => x.GetByEmailAsync(_loginRequest.Email), Times.Once());

        Assert.That(response.Error, Is.Null);
        Assert.That(response.Success, Is.Not.Null);
        Assert.That(response.Success!.UserId, Is.EqualTo(UserId));
        Assert.That(response.Success.Email, Is.EqualTo(_userWithValidHash.Email));
        Assert.That(response.Success.FullName, Is.EqualTo(DataDictionary["FullName"].ToString()));
        Assert.That(response.Success.Token, Is.Not.Null.And.Not.Empty);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(response.Success.Token);
        Assert.That(jwt.Claims.Any(c => c.Type == ClaimTypes.Email && c.Value == _userWithValidHash.Email), Is.True);
    }

    [Test]
    public async Task AuthService_LoginAsync_UnknownEmail_ReturnsGenericFailure()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_unknownEmailLoginRequest.Email))
            .ReturnsAsync((User?)null);

        var response = await _authService.LoginAsync(_unknownEmailLoginRequest);

        Assert.That(response.Success, Is.Null);
        Assert.That(response.Error, Is.Not.Null);
        Assert.That(response.Error!.Message, Is.EqualTo(InvalidCredentialsMessage));
    }

    [Test]
    public async Task AuthService_LoginAsync_UnknownEmail_StillVerifiesPasswordAgainstDummyHash()
    {
        var hasherMock = new Mock<IPasswordHasher>();
        const string dummyHash = "$2a$11$timing.safe.dummy.hash.value.here.ok";
        hasherMock.SetupGet(x => x.TimingSafeDummyHash).Returns(dummyHash);
        hasherMock.Setup(x => x.Verify(It.IsAny<string>(), dummyHash)).Returns(false);

        var authService = new AuthService(
            _userRepositoryMock.Object,
            hasherMock.Object,
            new JwtTokenGenerator(Options.Create(TestJwtSettings.Default)));

        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_unknownEmailLoginRequest.Email))
            .ReturnsAsync((User?)null);

        await authService.LoginAsync(_unknownEmailLoginRequest);

        hasherMock.Verify(
            x => x.Verify(_unknownEmailLoginRequest.Password, dummyHash),
            Times.Once);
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

        Assert.That(wrongPasswordResponse.Success, Is.Null);
        Assert.That(wrongPasswordResponse.Error!.Message, Is.EqualTo(InvalidCredentialsMessage));
        Assert.That(wrongPasswordResponse.Error.Message, Is.EqualTo(unknownResponse.Error!.Message));
    }

    [Test]
    public void BcryptPasswordHasher_Verify_ReturnsFalse_WhenStoredHashIsMalformed()
    {
        var hasher = new BcryptPasswordHasher();

        var result = hasher.Verify(DataDictionary["Password"].ToString()!, "not-a-valid-bcrypt-hash");

        Assert.That(result, Is.False);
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

        Assert.That(response.Success, Is.Null);
        Assert.That(response.Error!.Message, Is.EqualTo(InvalidCredentialsMessage));
    }

    [Test]
    public async Task AuthService_LoginAsync_TokenClaimsMatchUser_AcceptsGetCurrentUserMapping()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email))
            .ReturnsAsync(_userWithValidHash);

        var loginResponse = await _authService.LoginAsync(_loginRequest);
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(loginResponse.Success!.Token);

        var userId = jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value;
        var email = jwt.Claims.First(c => c.Type == ClaimTypes.Email).Value;
        var name = jwt.Claims.First(c => c.Type == ClaimTypes.Name).Value;

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Name, name)
        ],
        authenticationType: "Test");

        _authController.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };

        var actionResult = _authController.GetCurrentUser();
        var result = actionResult.Result as OkObjectResult;
        var profile = result!.Value as UserProfileDto;

        Assert.That(profile!.UserId, Is.EqualTo(UserId));
        Assert.That(profile.Email, Is.EqualTo(_userWithValidHash.Email));
        Assert.That(profile.FullName, Is.EqualTo(DataDictionary["FullName"].ToString()));
    }

    #endregion
}
