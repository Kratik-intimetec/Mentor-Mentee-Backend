using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Services;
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
        var successResponse = new LoginResponseDto
        {
            Success = true,
            Message = "Login successful.",
            UserId = UserId,
            Email = _loginRequest.Email,
            FullName = DataDictionary["FullName"].ToString()!,
            Token = "jwt-token-value"
        };

        _authServiceMock.Setup(x => x.LoginAsync(It.IsAny<LoginRequestDto>())).ReturnsAsync(successResponse);

        var actionResult = await _authController.Login(_loginRequest);
        var result = actionResult.Result as OkObjectResult;

        var invoked = CollectInvokedMethodNames(_authServiceMock);
        Assert.That(invoked, Does.Contain(nameof(IAuthService.LoginAsync)));
        _authServiceMock.Verify(x => x.LoginAsync(It.IsAny<LoginRequestDto>()), Times.Once());

        Assert.That(result, Is.Not.Null);
        var response = result!.Value as LoginResponseDto;
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Success, Is.True);
        Assert.That(response.Token, Is.EqualTo("jwt-token-value"));
        Assert.That(response.Email, Is.EqualTo(_loginRequest.Email));
    }

    [Test]
    public async Task Login_Failure_ReturnsUnauthorized()
    {
        _authServiceMock.Setup(x => x.LoginAsync(It.IsAny<LoginRequestDto>())).ReturnsAsync(new LoginResponseDto
        {
            Success = false,
            Message = InvalidCredentialsMessage
        });

        var actionResult = await _authController.Login(_loginRequest);
        var result = actionResult.Result as UnauthorizedObjectResult;

        _authServiceMock.Verify(x => x.LoginAsync(It.IsAny<LoginRequestDto>()), Times.Once());

        Assert.That(result, Is.Not.Null);
        var response = result!.Value as LoginResponseDto;
        Assert.That(response!.Success, Is.False);
        Assert.That(response.Message, Is.EqualTo(InvalidCredentialsMessage));
    }

    [Test]
    public async Task Login_InvalidEmailFormat_ReturnsBadRequest()
    {
        _authController.ModelState.AddModelError("Email", "Please enter a valid email address.");

        var actionResult = await _authController.Login(_invalidEmailLoginRequest);
        var result = actionResult.Result as BadRequestObjectResult;

        _authServiceMock.Verify(x => x.LoginAsync(It.IsAny<LoginRequestDto>()), Times.Never);

        Assert.That(result, Is.Not.Null);
        var response = result!.Value as LoginResponseDto;
        Assert.That(response!.Success, Is.False);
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
    public async Task AuthService_LoginAsync_Success_ReturnsProfileAndToken()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email.Trim().ToLowerInvariant()))
            .ReturnsAsync(_userWithValidHash);

        var response = await _authService.LoginAsync(_loginRequest);

        var invoked = CollectInvokedMethodNames(_userRepositoryMock);
        Assert.That(invoked, Does.Contain(nameof(IUserRepository.GetByEmailAsync)));
        _userRepositoryMock.Verify(x => x.GetByEmailAsync(_loginRequest.Email.Trim().ToLowerInvariant()), Times.Once());

        Assert.That(response.Success, Is.True);
        Assert.That(response.Message, Is.EqualTo("Login successful."));
        Assert.That(response.UserId, Is.EqualTo(UserId));
        Assert.That(response.Email, Is.EqualTo(_userWithValidHash.Email));
        Assert.That(response.FullName, Is.EqualTo(DataDictionary["FullName"].ToString()));
        Assert.That(response.Token, Is.Not.Null.And.Not.Empty);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(response.Token);
        Assert.That(jwt.Claims.Any(c => c.Type == ClaimTypes.Email && c.Value == _userWithValidHash.Email), Is.True);
    }

    [Test]
    public async Task AuthService_LoginAsync_UnknownEmail_ReturnsGenericFailure()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_unknownEmailLoginRequest.Email.Trim().ToLowerInvariant()))
            .ReturnsAsync((User?)null);

        var response = await _authService.LoginAsync(_unknownEmailLoginRequest);

        Assert.That(response.Success, Is.False);
        Assert.That(response.Message, Is.EqualTo(InvalidCredentialsMessage));
        Assert.That(response.Token, Is.Null);
    }

    [Test]
    public async Task AuthService_LoginAsync_WrongPassword_ReturnsSameMessageAsUnknownEmail()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_unknownEmailLoginRequest.Email.Trim().ToLowerInvariant()))
            .ReturnsAsync((User?)null);
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email.Trim().ToLowerInvariant()))
            .ReturnsAsync(_userWithValidHash);

        var unknownResponse = await _authService.LoginAsync(_unknownEmailLoginRequest);
        var wrongPasswordResponse = await _authService.LoginAsync(new LoginRequestDto
        {
            Email = _loginRequest.Email,
            Password = "WrongPassword!"
        });

        Assert.That(wrongPasswordResponse.Success, Is.False);
        Assert.That(wrongPasswordResponse.Message, Is.EqualTo(InvalidCredentialsMessage));
        Assert.That(wrongPasswordResponse.Success, Is.EqualTo(unknownResponse.Success));
        Assert.That(wrongPasswordResponse.Message, Is.EqualTo(unknownResponse.Message));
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

        Assert.That(response.Success, Is.False);
        Assert.That(response.Message, Is.EqualTo(InvalidCredentialsMessage));
    }

    [Test]
    public async Task AuthService_LoginAsync_TokenClaimsMatchUser_AcceptsGetCurrentUserMapping()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync(_loginRequest.Email.Trim().ToLowerInvariant()))
            .ReturnsAsync(_userWithValidHash);

        var loginResponse = await _authService.LoginAsync(_loginRequest);
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(loginResponse.Token!);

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