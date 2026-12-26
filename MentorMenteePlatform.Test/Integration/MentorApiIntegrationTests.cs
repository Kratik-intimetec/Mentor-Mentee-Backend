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
public class MentorApiIntegrationTests
{
    private MentorMenteeWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;
    private string _mentorToken = string.Empty;
    private string _otherMentorToken = string.Empty;
    private string _menteeToken = string.Empty;
    private int _pendingRequestId;
    private int _otherMentorRequestId;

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

        var mentor = CreateUser("mentor.dash@example.com", "Sarah", "Miller", "Python", passwordHasher, 8);
        var otherMentor = CreateUser("mentor.other@example.com", "Other", "Mentor", "Java", passwordHasher, 7);
        var mentee = CreateUser("mentee.req@example.com", "Yash", "Gupta", "Python", passwordHasher);
        var mentee2 = CreateUser("mentee2.req@example.com", "Neha", "Kapoor", "Python", passwordHasher);
        context.Users.AddRange(mentor, otherMentor, mentee, mentee2);
        context.SaveChanges();

        context.UserRoles.AddRange(
            new UserRole { UserId = mentor.Id, RoleId = mentorRole.Id },
            new UserRole { UserId = otherMentor.Id, RoleId = mentorRole.Id },
            new UserRole { UserId = mentee.Id, RoleId = menteeRole.Id },
            new UserRole { UserId = mentee2.Id, RoleId = menteeRole.Id });
        context.SaveChanges();

        var mentorship = new Mentorship
        {
            MentorUserId = mentor.Id,
            MenteeUserId = mentee.Id,
            Status = MentorshipStatus.Active,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-5)
        };
        context.Mentorships.Add(mentorship);
        context.SaveChanges();

        context.Sessions.AddRange(
            new Session
            {
                MentorId = mentor.Id,
                Topic = "Future",
                StartTimeUtc = DateTime.UtcNow.AddHours(5),
                DurationMinutes = 30,
                MeetingType = MeetingType.Online,
                MeetingLink = "https://meet.example/m1",
                CreatedAt = DateTime.UtcNow,
                Participants = [new SessionParticipant { MenteeId = mentee.Id }]
            },
            new Session
            {
                MentorId = mentor.Id,
                Topic = "Past",
                StartTimeUtc = DateTime.UtcNow.AddDays(-3),
                DurationMinutes = 30,
                MeetingType = MeetingType.Offline,
                CreatedAt = DateTime.UtcNow,
                Participants = [new SessionParticipant { MenteeId = mentee.Id }]
            });

        var pending = new MenteeRequest
        {
            MentorUserId = mentor.Id,
            MenteeUserId = mentee2.Id,
            RequestedSkills = "Python",
            Status = MenteeRequestStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };
        var otherPending = new MenteeRequest
        {
            MentorUserId = otherMentor.Id,
            MenteeUserId = mentee2.Id,
            RequestedSkills = "Java",
            Status = MenteeRequestStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };
        context.MenteeRequests.AddRange(pending, otherPending);
        context.SaveChanges();
        _pendingRequestId = pending.Id;
        _otherMentorRequestId = otherPending.Id;

        _mentorToken = await LoginAsync("mentor.dash@example.com");
        _otherMentorToken = await LoginAsync("mentor.other@example.com");
        _menteeToken = await LoginAsync("mentee.req@example.com");
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [Test]
    public async Task Summary_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/mentor/dashboard/summary");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Summary_WithMenteeToken_ReturnsForbidden()
    {
        using var request = AuthorizedGet("/api/mentor/dashboard/summary?timeZoneOffsetMinutes=330", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Summary_ReturnsPopulatedCounts()
    {
        using var request = AuthorizedGet("/api/mentor/dashboard/summary?timeZoneOffsetMinutes=330", _mentorToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<MentorDashboardSummaryDto>();
        Assert.That(body!.Name, Is.EqualTo("Sarah Miller"));
        Assert.That(body.ActiveMenteeCount, Is.GreaterThanOrEqualTo(1));
        Assert.That(body.PendingRequestCount, Is.GreaterThanOrEqualTo(0));
        Assert.That(body.AverageRating, Is.EqualTo(AppStrings.DefaultMentorRating));
    }

    [Test]
    public async Task UpcomingSessions_ReturnsMentorOwnSessions()
    {
        using var request = AuthorizedGet("/api/mentor/dashboard/upcoming-sessions", _mentorToken);
        var response = await _client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<List<MentorUpcomingSessionDto>>();
        Assert.That(body, Has.Count.EqualTo(1));
        Assert.That(body![0].MenteeName, Is.EqualTo("Yash Gupta"));
        Assert.That(body[0].MeetingLink, Is.EqualTo("https://meet.example/m1"));
    }

    [Test]
    public async Task Mentees_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/mentor/mentees");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Mentees_WithMenteeToken_ReturnsForbidden()
    {
        using var request = AuthorizedGet("/api/mentor/mentees", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Mentees_ReturnsOwnActiveMentees()
    {
        using var request = AuthorizedGet("/api/mentor/mentees", _mentorToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<List<MentorMenteeDto>>();
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Any(m => m.Name == "Yash Gupta"), Is.True);
        Assert.That(body.All(m => m.MenteeUserId > 0), Is.True);
    }

    [Test]
    public async Task Mentees_OtherMentor_DoesNotSeeFirstMentorsMentees()
    {
        using var request = AuthorizedGet("/api/mentor/mentees", _otherMentorToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<List<MentorMenteeDto>>();
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Any(m => m.Name == "Yash Gupta"), Is.False);
    }

    [Test]
    public async Task Accept_OtherMentorsRequest_ReturnsBadRequest()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/mentor/mentee-requests/{_otherMentorRequestId}/accept");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _mentorToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Accept_Twice_DoesNotDuplicateMentorship()
    {
        using var first = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/mentor/mentee-requests/{_pendingRequestId}/accept");
        first.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _mentorToken);
        var firstResponse = await _client.SendAsync(first);
        Assert.That(firstResponse.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        using var second = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/mentor/mentee-requests/{_pendingRequestId}/accept");
        second.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _mentorToken);
        var secondResponse = await _client.SendAsync(second);
        Assert.That(secondResponse.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var activeCount = context.Mentorships.Count(m =>
            m.MentorUserId == context.Users.Single(u => u.Email == "mentor.dash@example.com").Id
            && m.MenteeUserId == context.Users.Single(u => u.Email == "mentee2.req@example.com").Id
            && m.Status == MentorshipStatus.Active);
        Assert.That(activeCount, Is.EqualTo(1));

        using var menteesRequest = AuthorizedGet("/api/mentor/mentees", _mentorToken);
        var menteesResponse = await _client.SendAsync(menteesRequest);
        var mentees = await menteesResponse.Content.ReadFromJsonAsync<List<MentorMenteeDto>>();
        Assert.That(mentees!.Any(m => m.Name == "Neha Kapoor"), Is.True);
    }

    [Test]
    public async Task Profile_ReturnsOwnData()
    {
        using var request = AuthorizedGet("/api/mentor/profile", _mentorToken);
        var response = await _client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<MentorProfileDto>();
        Assert.That(body!.Email, Is.EqualTo("mentor.dash@example.com"));
        Assert.That(body.YearsOfExperience, Is.EqualTo(8));
        Assert.That(body.Skills.ToArray(), Is.EquivalentTo(new[] { "Python" }));
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = "Password123!"
        });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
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
        string skills,
        IPasswordHasher passwordHasher,
        int? years = null) =>
        new()
        {
            Email = email,
            FirstName = first,
            LastName = last,
            Skills = skills,
            YearsOfExperience = years,
            Status = UserStatus.Active,
            CreatedAtUtc = DateTime.UtcNow,
            PasswordHash = passwordHasher.Hash("Password123!")
        };
}
