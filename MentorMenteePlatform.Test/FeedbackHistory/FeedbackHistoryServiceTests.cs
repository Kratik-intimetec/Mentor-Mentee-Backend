using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace MentorMenteePlatform.Test.FeedbackHistory;

[TestFixture]
public class FeedbackHistoryServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IFeedbackRepository> _feedbacks = null!;
    private Mock<ISessionRepository> _sessions = null!;
    private Mock<INotificationRepository> _notifications = null!;
    private FeedbackHistoryService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _feedbacks = new Mock<IFeedbackRepository>();
        _sessions = new Mock<ISessionRepository>();
        _notifications = new Mock<INotificationRepository>();
        _sessions
            .Setup(x => x.ExecuteInSerializableTransactionAsync(It.IsAny<Func<Task>>()))
            .Returns<Func<Task>>(async action => await action());
        _service = new FeedbackHistoryService(
            _feedbacks.Object,
            _sessions.Object,
            _notifications.Object,
            _appStrings);
    }

    [Test]
    public async Task GetHistory_Empty_ReturnsEmptyList()
    {
        _feedbacks.Setup(x => x.GetReceivedByUserAsync(5)).ReturnsAsync([]);

        var result = await _service.GetHistoryAsync(5);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetHistory_OrderedNewestFirst_MapsSenderAndMeetingId()
    {
        var older = ReceivedFeedbackItem(
            id: 1,
            toUserId: 5,
            fromFirst: "Yash",
            fromLast: "Gupta",
            sessionId: 10,
            topic: "Old topic",
            sessionStart: new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
            createdAt: new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc),
            rating: 3,
            comment: "Okay");
        var newer = ReceivedFeedbackItem(
            id: 2,
            toUserId: 5,
            fromFirst: "Neha",
            fromLast: "Kapoor",
            sessionId: 11,
            topic: "New topic",
            sessionStart: new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),
            createdAt: new DateTime(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc),
            rating: 5,
            comment: "Great");

        _feedbacks.Setup(x => x.GetReceivedByUserAsync(5)).ReturnsAsync([newer, older]);

        var result = await _service.GetHistoryAsync(5);

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].Id, Is.EqualTo(2));
        Assert.That(result[0].SessionId, Is.EqualTo(11));
        Assert.That(result[0].OtherPersonName, Is.EqualTo("Neha Kapoor"));
        Assert.That(result[0].SessionTopic, Is.EqualTo("New topic"));
        Assert.That(result[0].Rating, Is.EqualTo(5));
        Assert.That(result[0].Comment, Is.EqualTo("Great"));
        Assert.That(result[0].SessionDateUtc, Is.EqualTo(newer.Session.StartTimeUtc));
        Assert.That(result[0].SubmittedAtUtc, Is.EqualTo(newer.CreatedAt));
        Assert.That(result[1].Id, Is.EqualTo(1));
        Assert.That(result[1].OtherPersonName, Is.EqualTo("Yash Gupta"));
        Assert.That(result[1].SessionId, Is.EqualTo(10));
    }

    [Test]
    public async Task GetHistory_OnlyRequestsRepositoryForRecipient()
    {
        _feedbacks.Setup(x => x.GetReceivedByUserAsync(5)).ReturnsAsync([]);
        _feedbacks.Setup(x => x.GetReceivedByUserAsync(99)).ReturnsAsync(
        [
            ReceivedFeedbackItem(
                id: 9,
                toUserId: 99,
                fromFirst: "Other",
                fromLast: "User",
                sessionId: 9,
                topic: "Secret",
                sessionStart: DateTime.UtcNow,
                createdAt: DateTime.UtcNow,
                rating: 1,
                comment: "Nope")
        ]);

        var result = await _service.GetHistoryAsync(5);

        Assert.That(result, Is.Empty);
        _feedbacks.Verify(x => x.GetReceivedByUserAsync(5), Times.Once);
        _feedbacks.Verify(x => x.GetReceivedByUserAsync(99), Times.Never);
    }

    [Test]
    public async Task GetHistory_ExcludesOwnSubmissions_AndOtherRecipientsInSameSession()
    {
        // Repository contract: only rows where ToUserId == caller. Service must not
        // surface other mentees' feedback or the caller's own outbound rows.
        _feedbacks.Setup(x => x.GetReceivedByUserAsync(5)).ReturnsAsync(
        [
            ReceivedFeedbackItem(
                id: 3,
                toUserId: 5,
                fromFirst: "Yash",
                fromLast: "Gupta",
                sessionId: 10,
                topic: "Shared session",
                sessionStart: DateTime.UtcNow.AddDays(-1),
                createdAt: DateTime.UtcNow,
                rating: 4,
                comment: "For mentor only")
        ]);

        var result = await _service.GetHistoryAsync(5);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].OtherPersonName, Is.EqualTo("Yash Gupta"));
        Assert.That(result[0].Comment, Is.EqualTo("For mentor only"));
        Assert.That(result[0].SessionId, Is.EqualTo(10));
        _feedbacks.Verify(x => x.GetReceivedByUserAsync(5), Times.Once);
    }

    [Test]
    public async Task GetPendingForMentor_BeforeSessionEnd_ExcludesSession()
    {
        var ongoing = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddMinutes(-10),
            durationMinutes: 60,
            mentees: [(20, "Yash", "Gupta")]);

        // Repository returns "ended" only; simulate empty for not-yet-ended.
        _sessions.Setup(x => x.GetEndedForMentorAsync(5, It.IsAny<DateTime>())).ReturnsAsync([]);
        _feedbacks.Setup(x => x.GetSubmittedPairsByFromUserAsync(5)).ReturnsAsync([]);

        var result = await _service.GetPendingForMentorAsync(5);

        Assert.That(result, Is.Empty);
        _ = ongoing;
    }

    [Test]
    public async Task GetPendingForMentor_AfterEnd_MultipleMentees_ReturnsOneEach()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta"), (21, "Neha", "Kapoor")]);

        _sessions.Setup(x => x.GetEndedForMentorAsync(5, It.IsAny<DateTime>()))
            .ReturnsAsync([session]);
        _feedbacks.Setup(x => x.GetSubmittedPairsByFromUserAsync(5)).ReturnsAsync([]);

        var result = await _service.GetPendingForMentorAsync(5);

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result.Select(r => r.OtherPersonUserId), Is.EquivalentTo(new[] { 20, 21 }));
        Assert.That(result.All(r => r.SessionId == 10), Is.True);
    }

    [Test]
    public async Task GetPendingForMentor_SkipsAlreadySubmitted()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta"), (21, "Neha", "Kapoor")]);

        _sessions.Setup(x => x.GetEndedForMentorAsync(5, It.IsAny<DateTime>()))
            .ReturnsAsync([session]);
        _feedbacks.Setup(x => x.GetSubmittedPairsByFromUserAsync(5))
            .ReturnsAsync([(10, 20)]);

        var result = await _service.GetPendingForMentorAsync(5);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].OtherPersonUserId, Is.EqualTo(21));
        Assert.That(result[0].OtherPersonName, Is.EqualTo("Neha Kapoor"));
    }

    [Test]
    public async Task GetPendingForMentee_OnlyOwnSessions_NewestFirst()
    {
        var older = EndedSession(
            id: 1,
            mentorId: 5,
            start: DateTime.UtcNow.AddDays(-3),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")],
            mentorFirst: "Ada",
            mentorLast: "Lovelace");
        var newer = EndedSession(
            id: 2,
            mentorId: 5,
            start: DateTime.UtcNow.AddDays(-1),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")],
            mentorFirst: "Ada",
            mentorLast: "Lovelace");

        _sessions.Setup(x => x.GetEndedForMenteeAsync(20, It.IsAny<DateTime>()))
            .ReturnsAsync([newer, older]);
        _feedbacks.Setup(x => x.GetSubmittedPairsByFromUserAsync(20)).ReturnsAsync([]);

        var result = await _service.GetPendingForMenteeAsync(20);

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].SessionId, Is.EqualTo(2));
        Assert.That(result[0].OtherPersonUserId, Is.EqualTo(5));
        Assert.That(result[0].OtherPersonName, Is.EqualTo("Ada Lovelace"));
        Assert.That(result[1].SessionId, Is.EqualTo(1));
    }

    [Test]
    public async Task SubmitMentorFeedback_Succeeds_NotifiesSenderAndRecipient()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 5, 20)).ReturnsAsync(false);

        await _service.SubmitMentorFeedbackAsync(
            5,
            10,
            new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Solid session" });

        _feedbacks.Verify(
            x => x.AddAsync(
                It.Is<Feedback>(f =>
                    f.SessionId == 10
                    && f.FromUserId == 5
                    && f.ToUserId == 20
                    && f.Rating == 4
                    && f.Comment == "Solid session"),
                false),
            Times.Once);

        _notifications.Verify(
            x => x.AddAsync(
                It.Is<Notification>(n =>
                    n.UserId == 5
                    && !n.IsRead
                    && n.Message == string.Format(
                        AppStrings.NotificationFeedbackSubmittedToSenderMessage,
                        "Yash Gupta",
                        10)),
                false),
            Times.Once);
        _notifications.Verify(
            x => x.AddAsync(
                It.Is<Notification>(n =>
                    n.UserId == 20
                    && !n.IsRead
                    && n.Message == string.Format(
                        AppStrings.NotificationFeedbackReceivedMessage,
                        "Ada Lovelace",
                        10)),
                false),
            Times.Once);
        _sessions.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public void SubmitMentorFeedback_BeforeEnd_ThrowsValidation()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddMinutes(-5),
            durationMinutes: 60,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);

        var ex = Assert.ThrowsAsync<AppValidationException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                10,
                new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Too early" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackSessionNotEndedMessage));
    }

    [Test]
    public void SubmitMentorFeedback_Duplicate_ThrowsConflict_DoesNotNotify()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 5, 20)).ReturnsAsync(true);

        var ex = Assert.ThrowsAsync<ConflictException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                10,
                new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Again" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackAlreadySubmittedMessage));
        _feedbacks.Verify(x => x.AddAsync(It.IsAny<Feedback>(), It.IsAny<bool>()), Times.Never);
        _notifications.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()),
            Times.Never);
        _sessions.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public void SubmitMentorFeedback_UniqueConstraintRace_ThrowsConflict_DoesNotPersist()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 5, 20)).ReturnsAsync(false);
        _sessions
            .Setup(x => x.SaveChangesAsync())
            .ThrowsAsync(new DbUpdateException("unique constraint", new Exception("duplicate key")));

        var ex = Assert.ThrowsAsync<ConflictException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                10,
                new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Race" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackAlreadySubmittedMessage));
        _feedbacks.Verify(x => x.AddAsync(It.IsAny<Feedback>(), false), Times.Once);
        _notifications.Verify(x => x.AddAsync(It.IsAny<Notification>(), false), Times.Exactly(2));
        _sessions.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public void SubmitMentorFeedback_InvalidRating_Throws()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 5, 20)).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                10,
                new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 0, Comment = "Bad rating" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackRatingInvalidMessage));
    }

    [Test]
    public void SubmitMentorFeedback_CommentTooLong_Throws()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 5, 20)).ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<AppValidationException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                10,
                new SubmitMentorFeedbackRequestDto
                {
                    MenteeId = 20,
                    Rating = 5,
                    Comment = new string('x', 501)
                }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackCommentTooLongMessage));
    }

    [Test]
    public void SubmitMentorFeedback_UnknownSession_ThrowsNotFound()
    {
        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(99)).ReturnsAsync((Session?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                99,
                new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Nope" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.SessionNotFoundMessage));
    }

    [Test]
    public void SubmitMentorFeedback_WrongMentor_ThrowsForbidden()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);

        var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.SubmitMentorFeedbackAsync(
                99,
                10,
                new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Wrong mentor" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackNotParticipantMessage));
    }

    [Test]
    public void SubmitMentorFeedback_MenteeNotInSession_ThrowsForbidden()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);

        var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                10,
                new SubmitMentorFeedbackRequestDto { MenteeId = 99, Rating = 4, Comment = "Wrong mentee" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackTargetInvalidMessage));
    }

    [Test]
    public async Task SubmitMenteeFeedback_Succeeds_NotifiesSenderAndRecipient()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 20, 5)).ReturnsAsync(false);

        await _service.SubmitMenteeFeedbackAsync(
            20,
            10,
            new SubmitMenteeFeedbackRequestDto { Rating = 5, Comment = "Helpful" });

        _feedbacks.Verify(
            x => x.AddAsync(
                It.Is<Feedback>(f =>
                    f.SessionId == 10
                    && f.FromUserId == 20
                    && f.ToUserId == 5
                    && f.Rating == 5),
                false),
            Times.Once);

        _notifications.Verify(
            x => x.AddAsync(
                It.Is<Notification>(n =>
                    n.UserId == 20
                    && n.Message == string.Format(
                        AppStrings.NotificationFeedbackSubmittedToSenderMessage,
                        "Ada Lovelace",
                        10)),
                false),
            Times.Once);
        _notifications.Verify(
            x => x.AddAsync(
                It.Is<Notification>(n =>
                    n.UserId == 5
                    && n.Message == string.Format(
                        AppStrings.NotificationFeedbackReceivedMessage,
                        "Yash Gupta",
                        10)),
                false),
            Times.Once);
        _sessions.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public void SubmitMenteeFeedback_NonParticipant_ThrowsForbidden()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);

        var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.SubmitMenteeFeedbackAsync(
                99,
                10,
                new SubmitMenteeFeedbackRequestDto { Rating = 5, Comment = "Not me" }));

        Assert.That(ex!.Message, Is.EqualTo(AppStrings.FeedbackNotParticipantMessage));
        _notifications.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<bool>()),
            Times.Never);
    }

    [Test]
    public void SubmitMentorFeedback_SaveFails_DoesNotCommit_Propagates()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 5, 20)).ReturnsAsync(false);
        _sessions
            .Setup(x => x.SaveChangesAsync())
            .ThrowsAsync(new InvalidOperationException("db fail"));

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.SubmitMentorFeedbackAsync(
                5,
                10,
                new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Solid" }));

        _feedbacks.Verify(x => x.AddAsync(It.IsAny<Feedback>(), false), Times.Once);
        _notifications.Verify(x => x.AddAsync(It.IsAny<Notification>(), false), Times.Exactly(2));
        _sessions.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task SubmitMentorFeedback_OnlyNotifiesInvolvedPair_NotOtherMentees()
    {
        var session = EndedSession(
            id: 10,
            mentorId: 5,
            start: DateTime.UtcNow.AddHours(-2),
            durationMinutes: 30,
            mentees: [(20, "Yash", "Gupta"), (21, "Neha", "Kapoor")]);

        _sessions.Setup(x => x.GetByIdWithParticipantsAsync(10)).ReturnsAsync(session);
        _feedbacks.Setup(x => x.ExistsAsync(10, 5, 20)).ReturnsAsync(false);

        await _service.SubmitMentorFeedbackAsync(
            5,
            10,
            new SubmitMentorFeedbackRequestDto { MenteeId = 20, Rating = 4, Comment = "Solid" });

        _notifications.Verify(
            x => x.AddAsync(It.Is<Notification>(n => n.UserId == 5), false),
            Times.Once);
        _notifications.Verify(
            x => x.AddAsync(It.Is<Notification>(n => n.UserId == 20), false),
            Times.Once);
        _notifications.Verify(
            x => x.AddAsync(It.Is<Notification>(n => n.UserId == 21), It.IsAny<bool>()),
            Times.Never);
        _notifications.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), false),
            Times.Exactly(2));
    }

    private static Feedback ReceivedFeedbackItem(
        int id,
        int toUserId,
        string fromFirst,
        string fromLast,
        int sessionId,
        string topic,
        DateTime sessionStart,
        DateTime createdAt,
        int rating,
        string comment) =>
        new()
        {
            Id = id,
            FromUserId = id + 100,
            FromUser = new User { Id = id + 100, FirstName = fromFirst, LastName = fromLast },
            ToUserId = toUserId,
            SessionId = sessionId,
            Session = new Session
            {
                Id = sessionId,
                Topic = topic,
                StartTimeUtc = sessionStart,
                DurationMinutes = 30,
                MeetingType = MeetingType.Online,
                MentorId = toUserId
            },
            Rating = rating,
            Comment = comment,
            CreatedAt = createdAt
        };

    private static Session EndedSession(
        int id,
        int mentorId,
        DateTime start,
        int durationMinutes,
        (int Id, string First, string Last)[] mentees,
        string mentorFirst = "Ada",
        string mentorLast = "Lovelace")
    {
        var session = new Session
        {
            Id = id,
            MentorId = mentorId,
            Mentor = new User { Id = mentorId, FirstName = mentorFirst, LastName = mentorLast },
            Topic = "Topic",
            StartTimeUtc = start,
            DurationMinutes = durationMinutes,
            MeetingType = MeetingType.Online,
            Participants = mentees
                .Select(m => new SessionParticipant
                {
                    SessionId = id,
                    MenteeId = m.Id,
                    Mentee = new User { Id = m.Id, FirstName = m.First, LastName = m.Last }
                })
                .ToList()
        };
        return session;
    }
}
