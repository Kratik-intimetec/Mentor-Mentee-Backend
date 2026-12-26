using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;

namespace MentorMenteePlatform.Application.Services;

public class MentorSessionService : IMentorSessionService
{
    private readonly IUserRepository _userRepository;
    private readonly IMentorshipRepository _mentorshipRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IAppStrings _appStrings;

    public MentorSessionService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        ISessionRepository sessionRepository,
        INotificationRepository notificationRepository,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _mentorshipRepository = mentorshipRepository;
        _sessionRepository = sessionRepository;
        _notificationRepository = notificationRepository;
        _appStrings = appStrings;
    }

    public async Task<MentorSessionDto> CreateSessionAsync(
        int mentorUserId,
        CreateMentorSessionRequestDto request)
    {
        var mentor = await RequireMentorAsync(mentorUserId);
        var topic = (request.Topic ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(topic))
        {
            throw new AppValidationException(_appStrings.SessionTopicRequired);
        }

        var startTimeUtc = DateTime.SpecifyKind(request.StartTimeUtc, DateTimeKind.Utc);
        if (startTimeUtc <= DateTime.UtcNow)
        {
            throw new AppValidationException(_appStrings.SessionStartMustBeFuture);
        }

        var durationMinutes = request.DurationMinutes <= 0
            ? _appStrings.DefaultSessionDuration
            : request.DurationMinutes;
        if (durationMinutes <= 0)
        {
            throw new AppValidationException(_appStrings.SessionDurationInvalid);
        }

        if (!TryParseMeetingType(request.MeetingType, out var meetingType))
        {
            throw new AppValidationException(_appStrings.SessionMeetingTypeInvalid);
        }

        var meetingLink = string.IsNullOrWhiteSpace(request.MeetingLink)
            ? null
            : request.MeetingLink.Trim();

        if (meetingType == MeetingType.Online)
        {
            if (!IsValidHttpsLink(meetingLink))
            {
                throw new AppValidationException(_appStrings.SessionOnlineLinkRequired);
            }
        }
        else if (meetingLink is not null)
        {
            throw new AppValidationException(_appStrings.SessionOfflineMustNotHaveLink);
        }

        var menteeIds = (request.MenteeUserIds ?? [])
            .Where(id => id > 0)
            .ToList();
        if (menteeIds.Count == 0)
        {
            throw new AppValidationException(_appStrings.SessionMenteesRequired);
        }

        if (menteeIds.Count != menteeIds.Distinct().Count())
        {
            throw new AppValidationException(_appStrings.SessionMenteeDuplicate);
        }

        foreach (var menteeId in menteeIds)
        {
            var active = await _mentorshipRepository.GetActiveMentorshipAsync(mentorUserId, menteeId);
            if (active is null)
            {
                throw new AppValidationException(_appStrings.SessionMenteeNotAccepted);
            }
        }

        var endTimeUtc = SessionTimeRange.GetEndUtc(startTimeUtc, durationMinutes);
        Session? created = null;

        await _sessionRepository.ExecuteInSerializableTransactionAsync(async () =>
        {
            var overlapping = await _sessionRepository.GetMentorSessionsOverlappingAsync(
                mentorUserId,
                startTimeUtc,
                endTimeUtc);
            if (overlapping.Count > 0)
            {
                throw new ConflictException(_appStrings.SessionTimeConflict);
            }

            var session = new Session
            {
                MentorId = mentorUserId,
                Topic = topic,
                StartTimeUtc = startTimeUtc,
                DurationMinutes = durationMinutes,
                MeetingType = meetingType,
                MeetingLink = meetingLink,
                CreatedAt = DateTime.UtcNow,
                Participants = menteeIds
                    .Select(id => new SessionParticipant { MenteeId = id })
                    .ToList()
            };

            await _sessionRepository.AddAsync(session, saveChanges: false);

            var mentorName = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName);
            foreach (var menteeId in menteeIds)
            {
                await _notificationRepository.AddAsync(
                    new Notification
                    {
                        UserId = menteeId,
                        Message = string.Format(
                            _appStrings.NotificationSessionScheduledTemplate,
                            mentorName,
                            topic),
                        IsRead = false,
                        CreatedAtUtc = DateTime.UtcNow
                    },
                    saveChanges: false);
            }

            await _sessionRepository.SaveChangesAsync();
            created = session;
        });

        var loaded = created is null
            ? null
            : await _sessionRepository.GetByIdForMentorAsync(created.Id, mentorUserId);

        return MapMentorSession(loaded ?? created!);
    }

    public async Task<IReadOnlyList<MentorSessionDto>> GetUpcomingSessionsAsync(int mentorUserId)
    {
        await RequireMentorAsync(mentorUserId);
        var sessions = await _sessionRepository.GetUpcomingForMentorAsync(mentorUserId, DateTime.UtcNow);
        return sessions.Select(MapMentorSession).ToList();
    }

    public async Task<MentorSessionDto> GetSessionAsync(int mentorUserId, int sessionId)
    {
        await RequireMentorAsync(mentorUserId);
        var session = await _sessionRepository.GetByIdForMentorAsync(sessionId, mentorUserId)
            ?? throw new AppValidationException(_appStrings.SessionNotFound);

        return MapMentorSession(session);
    }

    public async Task<MentorSessionDto> RescheduleSessionAsync(
        int mentorUserId,
        int sessionId,
        RescheduleMentorSessionRequestDto request)
    {
        var mentor = await RequireMentorAsync(mentorUserId);
        var validated = ValidateScheduleRequest(
            request.Topic,
            request.StartTimeUtc,
            request.DurationMinutes,
            request.MeetingType,
            request.MeetingLink,
            request.MenteeUserIds);

        foreach (var menteeId in validated.MenteeIds)
        {
            var active = await _mentorshipRepository.GetActiveMentorshipAsync(mentorUserId, menteeId);
            if (active is null)
            {
                throw new AppValidationException(_appStrings.SessionMenteeNotAccepted);
            }
        }

        Session? updated = null;

        await _sessionRepository.ExecuteInSerializableTransactionAsync(async () =>
        {
            var session = await _sessionRepository.GetTrackedByIdForMentorAsync(sessionId, mentorUserId)
                ?? throw new AppValidationException(_appStrings.SessionNotFound);

            var overlapping = await _sessionRepository.GetMentorSessionsOverlappingExcludingAsync(
                mentorUserId,
                validated.StartTimeUtc,
                validated.EndTimeUtc,
                sessionId);
            if (overlapping.Count > 0)
            {
                throw new ConflictException(_appStrings.SessionTimeConflict);
            }

            session.Topic = validated.Topic;
            session.StartTimeUtc = validated.StartTimeUtc;
            session.DurationMinutes = validated.DurationMinutes;
            session.MeetingType = validated.MeetingType;
            session.MeetingLink = validated.MeetingLink;

            session.Participants.Clear();
            foreach (var menteeId in validated.MenteeIds)
            {
                session.Participants.Add(new SessionParticipant { SessionId = sessionId, MenteeId = menteeId });
            }

            var mentorName = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName);
            foreach (var menteeId in validated.MenteeIds)
            {
                await _notificationRepository.AddAsync(
                    new Notification
                    {
                        UserId = menteeId,
                        Message = string.Format(
                            _appStrings.NotificationSessionRescheduledTemplate,
                            mentorName,
                            validated.Topic),
                        IsRead = false,
                        CreatedAtUtc = DateTime.UtcNow
                    },
                    saveChanges: false);
            }

            await _sessionRepository.SaveChangesAsync();
            updated = session;
        });

        var loaded = updated is null
            ? null
            : await _sessionRepository.GetByIdForMentorAsync(updated.Id, mentorUserId);

        return MapMentorSession(loaded ?? updated!);
    }

    private ValidatedScheduleRequest ValidateScheduleRequest(
        string? topicRaw,
        DateTime startTimeRaw,
        int durationMinutesRaw,
        string? meetingTypeRaw,
        string? meetingLinkRaw,
        List<int>? menteeUserIds)
    {
        var topic = (topicRaw ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(topic))
        {
            throw new AppValidationException(_appStrings.SessionTopicRequired);
        }

        var startTimeUtc = DateTime.SpecifyKind(startTimeRaw, DateTimeKind.Utc);
        if (startTimeUtc <= DateTime.UtcNow)
        {
            throw new AppValidationException(_appStrings.SessionStartMustBeFuture);
        }

        var durationMinutes = durationMinutesRaw <= 0
            ? _appStrings.DefaultSessionDuration
            : durationMinutesRaw;
        if (durationMinutes <= 0)
        {
            throw new AppValidationException(_appStrings.SessionDurationInvalid);
        }

        if (!TryParseMeetingType(meetingTypeRaw, out var meetingType))
        {
            throw new AppValidationException(_appStrings.SessionMeetingTypeInvalid);
        }

        var meetingLink = string.IsNullOrWhiteSpace(meetingLinkRaw)
            ? null
            : meetingLinkRaw.Trim();

        if (meetingType == MeetingType.Online)
        {
            if (!IsValidHttpsLink(meetingLink))
            {
                throw new AppValidationException(_appStrings.SessionOnlineLinkRequired);
            }
        }
        else if (meetingLink is not null)
        {
            throw new AppValidationException(_appStrings.SessionOfflineMustNotHaveLink);
        }

        var menteeIds = (menteeUserIds ?? [])
            .Where(id => id > 0)
            .ToList();
        if (menteeIds.Count == 0)
        {
            throw new AppValidationException(_appStrings.SessionMenteesRequired);
        }

        if (menteeIds.Count != menteeIds.Distinct().Count())
        {
            throw new AppValidationException(_appStrings.SessionMenteeDuplicate);
        }

        return new ValidatedScheduleRequest(
            topic,
            startTimeUtc,
            durationMinutes,
            SessionTimeRange.GetEndUtc(startTimeUtc, durationMinutes),
            meetingType,
            meetingLink,
            menteeIds);
    }

    private sealed record ValidatedScheduleRequest(
        string Topic,
        DateTime StartTimeUtc,
        int DurationMinutes,
        DateTime EndTimeUtc,
        MeetingType MeetingType,
        string? MeetingLink,
        List<int> MenteeIds);

    private static bool TryParseMeetingType(string? value, out MeetingType meetingType)
    {
        meetingType = MeetingType.Offline;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out meetingType)
            && Enum.IsDefined(meetingType);
    }

    private static bool IsValidHttpsLink(string? link) =>
        Uri.TryCreate(link, UriKind.Absolute, out var uri)
        && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

    private static MentorSessionDto MapMentorSession(Session session) =>
        new()
        {
            Id = session.Id,
            Topic = session.Topic,
            StartTimeUtc = session.StartTimeUtc,
            DurationMinutes = session.DurationMinutes,
            MeetingType = session.MeetingType.ToString(),
            MeetingLink = session.MeetingLink,
            Participants = session.Participants
                .Select(p => new MentorSessionParticipantDto
                {
                    MenteeUserId = p.MenteeId,
                    Name = p.Mentee is null
                        ? string.Empty
                        : SkillOverlap.FormatFullName(p.Mentee.FirstName, p.Mentee.LastName),
                    Email = p.Mentee?.Email ?? string.Empty
                })
                .OrderBy(p => p.Name)
                .ToList()
        };

    private async Task<User> RequireMentorAsync(int mentorUserId)
    {
        var user = await _userRepository.GetByIdAsync(mentorUserId)
            ?? throw new AppValidationException(_appStrings.MentorNotFound);

        var roleName = user.UserRoles.FirstOrDefault()?.Role.Name ?? string.Empty;
        if (!string.Equals(roleName, _appStrings.RoleMentor, StringComparison.Ordinal))
        {
            throw new AppValidationException(_appStrings.MentorRoleRequired);
        }

        return user;
    }
}
