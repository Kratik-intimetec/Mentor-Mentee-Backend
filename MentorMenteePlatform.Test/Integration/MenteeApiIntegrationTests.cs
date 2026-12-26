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
public class MenteeApiIntegrationTests
{
    private MentorMenteeWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;
    private int _pythonSkillId;
    private int _javaSkillId;
    private int _cppSkillId;
    private string _menteeToken = string.Empty;
    private string _mentorToken = string.Empty;
    private int _menteeUserId;
    private int _otherMenteeUserId;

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

        var python = new MenteeSkill { Name = "Python" };
        var java = new MenteeSkill { Name = "Java" };
        var cpp = new MenteeSkill { Name = "C++" };
        context.MenteeSkills.AddRange(python, java, cpp);
        context.SaveChanges();
        _pythonSkillId = python.Id;
        _javaSkillId = java.Id;
        _cppSkillId = cpp.Id;

        var mentee = CreateUser("mentee.dash@example.com", "Yash", "Mentee", "Python", passwordHasher);
        var otherMentee = CreateUser("other.mentee@example.com", "Other", "Mentee", "Java", passwordHasher);
        var matchingMentor = CreateUser(
            "mentor.match@example.com",
            "Sarah",
            "Miller",
            "Python, React",
            passwordHasher,
            years: 6);
        var inactiveMentor = CreateUser(
            "mentor.inactive@example.com",
            "Inactive",
            "Mentor",
            "Python",
            passwordHasher,
            years: 7,
            status: UserStatus.PendingQuiz);
        var nonMatchingMentor = CreateUser(
            "mentor.nomatch@example.com",
            "No",
            "Overlap",
            "Go",
            passwordHasher,
            years: 8);

        context.Users.AddRange(mentee, otherMentee, matchingMentor, inactiveMentor, nonMatchingMentor);
        context.SaveChanges();

        context.UserRoles.AddRange(
            new UserRole { UserId = mentee.Id, RoleId = menteeRole.Id },
            new UserRole { UserId = otherMentee.Id, RoleId = menteeRole.Id },
            new UserRole { UserId = matchingMentor.Id, RoleId = mentorRole.Id },
            new UserRole { UserId = inactiveMentor.Id, RoleId = mentorRole.Id },
            new UserRole { UserId = nonMatchingMentor.Id, RoleId = mentorRole.Id });
        context.SaveChanges();

        _menteeUserId = mentee.Id;
        _otherMenteeUserId = otherMentee.Id;

        var pastMentorship = new Mentorship
        {
            MenteeUserId = mentee.Id,
            MentorUserId = matchingMentor.Id,
            Status = MentorshipStatus.Ended,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-10)
        };
        var activeMentorship = new Mentorship
        {
            MenteeUserId = mentee.Id,
            MentorUserId = matchingMentor.Id,
            Status = MentorshipStatus.Active,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-1)
        };
        var otherMentorship = new Mentorship
        {
            MenteeUserId = otherMentee.Id,
            MentorUserId = matchingMentor.Id,
            Status = MentorshipStatus.Active,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-1)
        };
        context.Mentorships.AddRange(pastMentorship, activeMentorship, otherMentorship);
        context.SaveChanges();

        context.Sessions.AddRange(
            new Session
            {
                MentorId = matchingMentor.Id,
                Topic = "Future Session",
                StartTimeUtc = DateTime.UtcNow.AddHours(3),
                DurationMinutes = 30,
                MeetingType = MeetingType.Online,
                MeetingLink = "https://meet.example/future",
                CreatedAt = DateTime.UtcNow,
                Participants = [new SessionParticipant { MenteeId = mentee.Id }]
            },
            new Session
            {
                MentorId = matchingMentor.Id,
                Topic = "Past Session",
                StartTimeUtc = DateTime.UtcNow.AddHours(-3),
                DurationMinutes = 30,
                MeetingType = MeetingType.Online,
                MeetingLink = "https://meet.example/past",
                CreatedAt = DateTime.UtcNow,
                Participants = [new SessionParticipant { MenteeId = mentee.Id }]
            },
            new Session
            {
                MentorId = matchingMentor.Id,
                Topic = "Other User Session",
                StartTimeUtc = DateTime.UtcNow.AddHours(4),
                DurationMinutes = 45,
                MeetingType = MeetingType.Online,
                MeetingLink = "https://meet.example/other",
                CreatedAt = DateTime.UtcNow,
                Participants = [new SessionParticipant { MenteeId = otherMentee.Id }]
            });
        context.SaveChanges();

        _menteeToken = await LoginAsync("mentee.dash@example.com", "Password123!");
        _mentorToken = await LoginAsync("mentor.match@example.com", "Password123!");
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
        var response = await _client.GetAsync("/api/mentee/dashboard/summary");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Summary_WithMentorToken_ReturnsForbidden()
    {
        using var request = AuthorizedGet("/api/mentee/dashboard/summary", _mentorToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Summary_ReturnsCurrentMentorAndUpcomingCount()
    {
        using var request = AuthorizedGet("/api/mentee/dashboard/summary", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content.ReadFromJsonAsync<MenteeDashboardSummaryDto>();
        Assert.That(body!.Name, Is.EqualTo("Yash Mentee"));
        Assert.That(body.UpcomingSessionCount, Is.EqualTo(1));
        Assert.That(body.CurrentMentorName, Is.EqualTo("Sarah Miller"));
    }

    [Test]
    public async Task RecommendedMentors_ExcludesInactiveAndNonMatching()
    {
        using var request = AuthorizedGet("/api/mentee/dashboard/recommended-mentors", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content.ReadFromJsonAsync<List<RecommendedMentorDto>>();
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Select(m => m.Name).ToArray(), Is.EquivalentTo(new[] { "Sarah Miller" }));
    }

    [Test]
    public async Task UpcomingSessions_ExcludesPastAndOtherUsers()
    {
        using var request = AuthorizedGet("/api/mentee/dashboard/upcoming-sessions", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content.ReadFromJsonAsync<List<UpcomingSessionDto>>();
        Assert.That(body, Has.Count.EqualTo(1));
        Assert.That(body![0].Title, Is.EqualTo("Future Session"));
        Assert.That(body[0].MeetingLink, Is.EqualTo("https://meet.example/future"));
    }

    [Test]
    public async Task Profile_ReturnsOwnDataOnly()
    {
        using var request = AuthorizedGet("/api/mentee/profile", _menteeToken);
        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content.ReadFromJsonAsync<MenteeProfileDto>();
        Assert.That(body!.UserId, Is.EqualTo(_menteeUserId));
        Assert.That(body.UserId, Is.Not.EqualTo(_otherMenteeUserId));
        Assert.That(body.Email, Is.EqualTo("mentee.dash@example.com"));
        Assert.That(body.Skills.Select(s => s.Name).ToArray(), Is.EquivalentTo(new[] { "Python" }));
    }

    [Test]
    public async Task UpdateSkills_PersistsAndAffectsRecommendations()
    {
        using var putRequest = new HttpRequestMessage(HttpMethod.Put, "/api/mentee/profile/skills");
        putRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _menteeToken);
        putRequest.Content = JsonContent.Create(new UpdateMenteeSkillsRequestDto
        {
            SkillIds = [_javaSkillId]
        });

        var putResponse = await _client.SendAsync(putRequest);
        Assert.That(putResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var mentorsRequest = AuthorizedGet("/api/mentee/dashboard/recommended-mentors", _menteeToken);
        var mentorsResponse = await _client.SendAsync(mentorsRequest);
        var mentors = await mentorsResponse.Content.ReadFromJsonAsync<List<RecommendedMentorDto>>();
        // No skill overlap → random Active mentor fallback (exactly one).
        Assert.That(mentors, Has.Count.EqualTo(1));
        Assert.That(mentors![0].Rating, Is.EqualTo((decimal)AppStrings.DefaultMentorRating));

        using var restore = new HttpRequestMessage(HttpMethod.Put, "/api/mentee/profile/skills");
        restore.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _menteeToken);
        restore.Content = JsonContent.Create(new UpdateMenteeSkillsRequestDto
        {
            SkillIds = [_pythonSkillId]
        });
        await _client.SendAsync(restore);
    }

    [Test]
    public async Task UpdateSkills_ZeroSkills_ReturnsBadRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/mentee/profile/skills");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _menteeToken);
        request.Content = JsonContent.Create(new UpdateMenteeSkillsRequestDto { SkillIds = [] });

        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task UpdateSkills_ThreeSkills_ReturnsBadRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/mentee/profile/skills");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _menteeToken);
        request.Content = JsonContent.Create(new UpdateMenteeSkillsRequestDto
        {
            SkillIds = [_pythonSkillId, _javaSkillId, _cppSkillId]
        });

        var response = await _client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = password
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
        int? years = null,
        UserStatus status = UserStatus.Active) =>
        new()
        {
            Email = email,
            FirstName = first,
            LastName = last,
            Skills = skills,
            YearsOfExperience = years,
            Status = status,
            CreatedAtUtc = DateTime.UtcNow,
            PasswordHash = passwordHasher.Hash("Password123!")
        };
}
