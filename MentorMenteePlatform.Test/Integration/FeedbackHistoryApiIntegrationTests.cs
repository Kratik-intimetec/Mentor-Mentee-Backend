using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace MentorMenteePlatform.Test.Integration;

[TestFixture]
public class FeedbackHistoryApiIntegrationTests
{
    private MentorMenteeWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;
    private string _mentorToken = string.Empty;
    private string _menteeToken = string.Empty;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _factory = new MentorMenteeWebApplicationFactory();
        _client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var appStrings = scope.ServiceProvider.GetRequiredService<IAppStrings>();

        context.Database.EnsureCreated();

        var mentorRole = new Role { Name = appStrings.RoleMentor };
        var menteeRole = new Role { Name = appStrings.RoleMentee };
        context.Roles.AddRange(mentorRole, menteeRole);
        context.SaveChanges();

        var mentor = CreateUser("fb.mentor@example.com", "Sarah", "Miller", passwordHasher);
        var mentee = CreateUser("fb.mentee@example.com", "Yash", "Gupta", passwordHasher);
        var otherMentor = CreateUser("fb.other@example.com", "Other", "Mentor", passwordHasher);
        context.Users.AddRange(mentor, mentee, otherMentor);
        context.SaveChanges();

        context.UserRoles.AddRange(
            new UserRole { UserId = mentor.Id, RoleId = mentorRole.Id },
            new UserRole { UserId = mentee.Id, RoleId = menteeRole.Id },
            new UserRole { UserId = otherMentor.Id, RoleId = mentorRole.Id });
        context.SaveChanges();

        var session = new Session
        {
            MentorId = mentor.Id,
            Topic = "Career chat",
            StartTimeUtc = DateTime.UtcNow.AddDays(-2),
            DurationMinutes = 30,
            MeetingType = MeetingType.Online,
            MeetingLink = "https://meet.example/fb",
            CreatedAt = DateTime.UtcNow.AddDays(-3),
            Participants = [new SessionParticipant { MenteeId = mentee.Id }]
        };
        context.Sessions.Add(session);
        context.SaveChanges();

        context.Feedbacks.AddRange(
            new MentorMenteePlatform.Domain.Entities.Feedback
            {
                SessionId = session.Id,
                FromUserId = mentor.Id,
                ToUserId = mentee.Id,
                Rating = 5,
                Comment = "Excellent mentee",
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new MentorMenteePlatform.Domain.Entities.Feedback
            {
                SessionId = session.Id,
                FromUserId = otherMentor.Id,
                ToUserId = mentee.Id,
                Rating = 2,
                Comment = "Not mine",
                CreatedAt = DateTime.UtcNow
            },
            new MentorMenteePlatform.Domain.Entities.Feedback
            {
                SessionId = session.Id,
                FromUserId = mentee.Id,
                ToUserId = mentor.Id,
                Rating = 4,
                Comment = "Helpful mentor",
                CreatedAt = DateTime.UtcNow.AddMinutes(-30)
            });
        context.SaveChanges();

        _mentorToken = await LoginAsync("fb.mentor@example.com");
        _menteeToken = await LoginAsync("fb.mentee@example.com");
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [Test]
    public async Task MentorHistory_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/mentor/feedback/history");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task MentorHistory_WithMenteeToken_ReturnsForbidden()
    {
        using var request = AuthorizedGet("/api/mentor/feedback/history", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task MenteeHistory_WithMentorToken_ReturnsForbidden()
    {
        using var request = AuthorizedGet("/api/mentee/feedback/history", _mentorToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task MentorHistory_ReturnsFeedbackReceivedFromMentees_NewestFirst()
    {
        using var request = AuthorizedGet("/api/mentor/feedback/history", _mentorToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content.ReadFromJsonAsync<List<FeedbackHistoryDto>>();
        Assert.That(body, Has.Count.EqualTo(1));
        Assert.That(body![0].OtherPersonName, Is.EqualTo("Yash Gupta"));
        Assert.That(body[0].SessionTopic, Is.EqualTo("Career chat"));
        Assert.That(body[0].Rating, Is.EqualTo(4));
        Assert.That(body[0].Comment, Is.EqualTo("Helpful mentor"));
        Assert.That(body[0].SessionId, Is.GreaterThan(0));
    }

    [Test]
    public async Task MenteeHistory_ReturnsFeedbackReceivedFromMentors_ExcludesOwnSubmission()
    {
        using var request = AuthorizedGet("/api/mentee/feedback/history", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content.ReadFromJsonAsync<List<FeedbackHistoryDto>>();
        Assert.That(body, Has.Count.EqualTo(2));
        Assert.That(body![0].OtherPersonName, Is.EqualTo("Other Mentor"));
        Assert.That(body[0].Comment, Is.EqualTo("Not mine"));
        Assert.That(body[1].OtherPersonName, Is.EqualTo("Sarah Miller"));
        Assert.That(body[1].Comment, Is.EqualTo("Excellent mentee"));
        Assert.That(body.All(item => item.Comment != "Helpful mentor"), Is.True);
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequestDto { Email = email, Password = "Password123!" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        return body!.Token;
    }

    private static HttpRequestMessage AuthorizedGet(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static User CreateUser(
        string email,
        string first,
        string last,
        IPasswordHasher passwordHasher) =>
        new()
        {
            Email = email,
            FirstName = first,
            LastName = last,
            PasswordHash = passwordHasher.Hash("Password123!"),
            Status = UserStatus.Active,
            Skills = "Python"
        };
}
