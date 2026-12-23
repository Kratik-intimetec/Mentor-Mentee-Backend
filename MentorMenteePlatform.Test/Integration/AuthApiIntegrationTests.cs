using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Infrastructure.Data;
using MentorMenteePlatform.Test.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;

namespace MentorMenteePlatform.Test.Integration;

[TestFixture]
public class AuthApiIntegrationTests
{
    private MentorMenteeWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;
    private LoginRequestDto _loginRequest = null!;
    private LoginRequestDto _invalidEmailLoginRequest = null!;
    private Dictionary<string, object> _data = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data.json");
        var json = File.ReadAllText(path);
        _data = JsonConvert.DeserializeObject<Dictionary<string, object>>(json)
            ?? throw new InvalidOperationException("Test data.json could not be loaded.");

        _loginRequest = JsonConvert.DeserializeObject<LoginRequestDto>(_data["LoginRequest"].ToString()!)!;
        _invalidEmailLoginRequest =
            JsonConvert.DeserializeObject<LoginRequestDto>(_data["InvalidEmailLoginRequest"].ToString()!)!;

        _factory = new MentorMenteeWebApplicationFactory();
        _client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        context.Database.EnsureCreated();
        context.Users.Add(new User
        {
            Email = _data["Email"].ToString()!,
            FirstName = _data["FirstName"].ToString()!,
            LastName = _data["LastName"].ToString()!,
            PasswordHash = passwordHasher.Hash(_data["Password"].ToString()!)
        });
        context.SaveChanges();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [Test]
    public async Task Login_InvalidEmail_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", _invalidEmailLoginRequest);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetMe_WithoutAuthorization_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Login_ThenGetMe_WithBearerToken_ReturnsProfile()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", _loginRequest);

        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.That(loginBody, Is.Not.Null);
        Assert.That(loginBody!.Token, Is.Not.Null.And.Not.Empty);
        Assert.That(loginBody.Email, Is.EqualTo(_loginRequest.Email));
        Assert.That(loginBody.FullName, Is.EqualTo(_data["FullName"].ToString()));
        Assert.That(
            loginBody.UserId,
            Is.EqualTo(Convert.ToInt32(_data["UserId"], CultureInfo.InvariantCulture)));

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginBody.Token);

        var meResponse = await _client.SendAsync(meRequest);

        Assert.That(meResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var profile = await meResponse.Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.That(profile, Is.Not.Null);
        Assert.That(profile!.Email, Is.EqualTo(_loginRequest.Email));
        Assert.That(profile.FullName, Is.EqualTo(_data["FullName"].ToString()));
        Assert.That(
            profile.UserId,
            Is.EqualTo(Convert.ToInt32(_data["UserId"], CultureInfo.InvariantCulture)));
    }

    [Test]
    public async Task GetMe_WithExpiredToken_ReturnsUnauthorized()
    {
        var token = CreateExpiredJwt();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetMe_WithTamperedSignature_ReturnsUnauthorized()
    {
        var token = await LoginAndGetTokenAsync();
        var tampered = TamperJwtSignature(token);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        var response = await _client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetMe_WithTamperedPayload_ReturnsUnauthorized()
    {
        var token = await LoginAndGetTokenAsync();
        var tampered = TamperJwtPayload(token);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        var response = await _client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private async Task<string> LoginAndGetTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", _loginRequest);
        loginResponse.EnsureSuccessStatusCode();
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        return loginBody!.Token;
    }

    private static string CreateExpiredJwt()
    {
        var settings = TestJwtSettings.Default;
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Email, "test.user@example.com"),
                new Claim(ClaimTypes.Name, "Test User")
            ],
            expires: DateTime.UtcNow.AddMinutes(-10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string TamperJwtSignature(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3 || parts[2].Length == 0)
        {
            return token + "invalid";
        }

        var signature = parts[2].ToCharArray();
        signature[0] = signature[0] == 'a' ? 'b' : 'a';
        parts[2] = new string(signature);
        return string.Join('.', parts);
    }

    private static string TamperJwtPayload(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3 || parts[1].Length == 0)
        {
            return token + ".tampered";
        }

        var payload = parts[1].ToCharArray();
        payload[^1] = payload[^1] == 'A' ? 'B' : 'A';
        parts[1] = new string(payload);
        return string.Join('.', parts);
    }
}