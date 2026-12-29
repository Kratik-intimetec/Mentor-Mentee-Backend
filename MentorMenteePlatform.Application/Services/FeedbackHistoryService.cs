using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Application.Services;

public class FeedbackHistoryService : IFeedbackHistoryService
{
    private readonly IFeedbackRepository _feedbackRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IAppStrings _appStrings;

    public FeedbackHistoryService(
        IFeedbackRepository feedbackRepository,
        ISessionRepository sessionRepository,
        INotificationRepository notificationRepository,
        IAppStrings appStrings)
    {
        _feedbackRepository = feedbackRepository;
        _sessionRepository = sessionRepository;
        _notificationRepository = notificationRepository;
        _appStrings = appStrings;
    }

    public async Task<IReadOnlyList<FeedbackHistoryDto>> GetHistoryAsync(int userId)
    {
        var items = await _feedbackRepository.GetReceivedByUserAsync(userId);

        return items
            .Select(f => new FeedbackHistoryDto
            {
                Id = f.Id,
                SessionId = f.SessionId,
                OtherPersonName = SkillOverlap.FormatFullName(
                    f.FromUser.FirstName,
                    f.FromUser.LastName),
                SessionTopic = f.Session.Topic,
                SessionDateUtc = f.Session.StartTimeUtc,
                Rating = f.Rating,
                Comment = f.Comment,
                SubmittedAtUtc = f.CreatedAt
            })
            .ToList();
    }

    public async Task<IReadOnlyList<PendingFeedbackDto>> GetPendingForMentorAsync(int mentorUserId)
    {
        var utcNow = DateTime.UtcNow;
        var sessions = await _sessionRepository.GetEndedForMentorAsync(mentorUserId, utcNow);
        var submitted = (await _feedbackRepository.GetSubmittedPairsByFromUserAsync(mentorUserId))
            .ToHashSet();

        var pending = new List<PendingFeedbackDto>();
        foreach (var session in sessions)
        {
            foreach (var participant in session.Participants)
            {
                if (submitted.Contains((session.Id, participant.MenteeId)))
                {
                    continue;
                }

                pending.Add(new PendingFeedbackDto
                {
                    SessionId = session.Id,
                    OtherPersonUserId = participant.MenteeId,
                    OtherPersonName = SkillOverlap.FormatFullName(
                        participant.Mentee.FirstName,
                        participant.Mentee.LastName)
                });
            }
        }

        return pending;
    }

    public async Task<IReadOnlyList<PendingFeedbackDto>> GetPendingForMenteeAsync(int menteeUserId)
    {
        var utcNow = DateTime.UtcNow;
        var sessions = await _sessionRepository.GetEndedForMenteeAsync(menteeUserId, utcNow);
        var submitted = (await _feedbackRepository.GetSubmittedPairsByFromUserAsync(menteeUserId))
            .ToHashSet();

        var pending = new List<PendingFeedbackDto>();
        foreach (var session in sessions)
        {
            if (submitted.Contains((session.Id, session.MentorId)))
            {
                continue;
            }

            pending.Add(new PendingFeedbackDto
            {
                SessionId = session.Id,
                OtherPersonUserId = session.MentorId,
                OtherPersonName = SkillOverlap.FormatFullName(
                    session.Mentor.FirstName,
                    session.Mentor.LastName)
            });
        }

        return pending;
    }

    public async Task SubmitMentorFeedbackAsync(
        int mentorUserId,
        int sessionId,
        SubmitMentorFeedbackRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var session = await RequireEndedSessionAsync(sessionId);
        if (session.MentorId != mentorUserId)
        {
            throw new ForbiddenException(_appStrings.FeedbackNotParticipant);
        }

        var participant = session.Participants.FirstOrDefault(p => p.MenteeId == request.MenteeId)
            ?? throw new ForbiddenException(_appStrings.FeedbackTargetInvalid);

        var senderName = SkillOverlap.FormatFullName(
            session.Mentor.FirstName,
            session.Mentor.LastName);
        var recipientName = SkillOverlap.FormatFullName(
            participant.Mentee.FirstName,
            participant.Mentee.LastName);

        await SubmitAsync(
            sessionId,
            fromUserId: mentorUserId,
            toUserId: request.MenteeId,
            senderName,
            recipientName,
            request.Rating,
            request.Comment);
    }

    public async Task SubmitMenteeFeedbackAsync(
        int menteeUserId,
        int sessionId,
        SubmitMenteeFeedbackRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var session = await RequireEndedSessionAsync(sessionId);
        var participant = session.Participants.FirstOrDefault(p => p.MenteeId == menteeUserId)
            ?? throw new ForbiddenException(_appStrings.FeedbackNotParticipant);

        var senderName = SkillOverlap.FormatFullName(
            participant.Mentee.FirstName,
            participant.Mentee.LastName);
        var recipientName = SkillOverlap.FormatFullName(
            session.Mentor.FirstName,
            session.Mentor.LastName);

        await SubmitAsync(
            sessionId,
            fromUserId: menteeUserId,
            toUserId: session.MentorId,
            senderName,
            recipientName,
            request.Rating,
            request.Comment);
    }

    private async Task<Session> RequireEndedSessionAsync(int sessionId)
    {
        var session = await _sessionRepository.GetByIdWithParticipantsAsync(sessionId)
            ?? throw new NotFoundException(_appStrings.SessionNotFound);

        var endUtc = SessionTimeRange.GetEndUtc(session.StartTimeUtc, session.DurationMinutes);
        if (endUtc > DateTime.UtcNow)
        {
            throw new AppValidationException(_appStrings.FeedbackSessionNotEnded);
        }

        return session;
    }

    private async Task SubmitAsync(
        int sessionId,
        int fromUserId,
        int toUserId,
        string senderName,
        string recipientName,
        int rating,
        string? comment)
    {
        ValidateRatingAndComment(rating, comment);

        await _sessionRepository.ExecuteInSerializableTransactionAsync(async () =>
        {
            if (await _feedbackRepository.ExistsAsync(sessionId, fromUserId, toUserId))
            {
                throw new ConflictException(_appStrings.FeedbackAlreadySubmitted);
            }

            var now = DateTime.UtcNow;
            await _feedbackRepository.AddAsync(
                new Feedback
                {
                    SessionId = sessionId,
                    FromUserId = fromUserId,
                    ToUserId = toUserId,
                    Rating = rating,
                    Comment = comment!.Trim(),
                    CreatedAt = now
                },
                saveChanges: false);

            await _notificationRepository.AddAsync(
                new Notification
                {
                    UserId = fromUserId,
                    Message = string.Format(
                        _appStrings.NotificationFeedbackSubmittedToSenderTemplate,
                        recipientName,
                        sessionId),
                    IsRead = false,
                    CreatedAtUtc = now
                },
                saveChanges: false);

            await _notificationRepository.AddAsync(
                new Notification
                {
                    UserId = toUserId,
                    Message = string.Format(
                        _appStrings.NotificationFeedbackReceivedTemplate,
                        senderName,
                        sessionId),
                    IsRead = false,
                    CreatedAtUtc = now
                },
                saveChanges: false);

            try
            {
                await _sessionRepository.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new ConflictException(_appStrings.FeedbackAlreadySubmitted);
            }
        });
    }

    private void ValidateRatingAndComment(int rating, string? comment)
    {
        if (rating < AppStrings.FeedbackRatingMin || rating > AppStrings.FeedbackRatingMax)
        {
            throw new AppValidationException(_appStrings.FeedbackRatingInvalid);
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new AppValidationException(_appStrings.FeedbackCommentRequired);
        }

        if (comment.Trim().Length > _appStrings.FeedbackCommentMaxChars)
        {
            throw new AppValidationException(_appStrings.FeedbackCommentTooLong);
        }
    }
}
