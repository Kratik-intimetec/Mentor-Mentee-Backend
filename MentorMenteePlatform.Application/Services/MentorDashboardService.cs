using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Application.Services;

public class MentorDashboardService : IMentorDashboardService
{
    public const int UpcomingSessionsLimit = 3;

    private readonly IUserRepository _userRepository;
    private readonly IMentorshipRepository _mentorshipRepository;
    private readonly IMenteeRequestRepository _menteeRequestRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IAppStrings _appStrings;

    public MentorDashboardService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        IMenteeRequestRepository menteeRequestRepository,
        INotificationRepository notificationRepository,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _mentorshipRepository = mentorshipRepository;
        _menteeRequestRepository = menteeRequestRepository;
        _notificationRepository = notificationRepository;
        _appStrings = appStrings;
    }

    public async Task<MentorDashboardSummaryDto> GetSummaryAsync(
        int mentorUserId,
        int timeZoneOffsetMinutes)
    {
        var mentor = await RequireMentorAsync(mentorUserId);
        var utcNow = DateTime.UtcNow;
        var (weekStart, weekEnd) = WeekWindow.GetUtcBounds(utcNow, timeZoneOffsetMinutes);

        return new MentorDashboardSummaryDto
        {
            Name = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName),
            Role = _appStrings.RoleMentor,
            ActiveMenteeCount = await _mentorshipRepository.CountActiveMentorshipsForMentorAsync(mentorUserId),
            SessionsThisWeekCount = await _mentorshipRepository.CountSessionsInRangeForMentorAsync(
                mentorUserId,
                weekStart,
                weekEnd),
            PendingRequestCount = await _menteeRequestRepository.CountPendingForMentorAsync(mentorUserId),
            AverageRating = null
        };
    }

    public async Task<IReadOnlyList<MentorUpcomingSessionDto>> GetUpcomingSessionsAsync(int mentorUserId)
    {
        await RequireMentorAsync(mentorUserId);
        var sessions = await _mentorshipRepository.GetUpcomingSessionsForMentorAsync(
            mentorUserId,
            DateTime.UtcNow,
            UpcomingSessionsLimit);

        return sessions
            .Select(session => new MentorUpcomingSessionDto
            {
                Id = session.Id,
                MenteeName = SkillOverlap.FormatFullName(
                    session.Mentorship.Mentee.FirstName,
                    session.Mentorship.Mentee.LastName),
                StartsAtUtc = session.StartsAtUtc,
                DurationMinutes = session.DurationMinutes,
                MeetingLink = string.IsNullOrWhiteSpace(session.MeetingLink)
                    ? null
                    : session.MeetingLink.Trim()
            })
            .ToList();
    }

    public async Task<IReadOnlyList<MentorMenteeRequestDto>> GetMenteeRequestsAsync(int mentorUserId)
    {
        await RequireMentorAsync(mentorUserId);
        var requests = await _menteeRequestRepository.GetPendingForMentorAsync(mentorUserId);

        return requests
            .Select(request => new MentorMenteeRequestDto
            {
                Id = request.Id,
                MenteeName = SkillOverlap.FormatFullName(
                    request.Mentee.FirstName,
                    request.Mentee.LastName),
                RequestedSkills = SkillOverlap.ParseSkillNames(request.RequestedSkills)
            })
            .ToList();
    }

    public async Task<IReadOnlyList<MentorMenteeDto>> GetMenteesAsync(int mentorUserId)
    {
        await RequireMentorAsync(mentorUserId);
        var mentorships = await _mentorshipRepository.GetActiveMentorshipsForMentorAsync(mentorUserId);

        return mentorships
            .Select(mentorship => new MentorMenteeDto
            {
                MenteeUserId = mentorship.MenteeUserId,
                Name = SkillOverlap.FormatFullName(
                    mentorship.Mentee.FirstName,
                    mentorship.Mentee.LastName),
                Skills = SkillOverlap.ParseSkillNames(mentorship.Mentee.Skills)
            })
            .ToList();
    }

    public async Task AcceptMenteeRequestAsync(int mentorUserId, int requestId)
    {
        var mentor = await RequireMentorAsync(mentorUserId);
        var request = await _menteeRequestRepository.GetByIdForMentorAsync(requestId, mentorUserId)
            ?? throw new AppValidationException(_appStrings.MenteeRequestNotFound);

        if (request.Status == MenteeRequestStatus.Accepted)
        {
            return;
        }

        if (request.Status != MenteeRequestStatus.Pending)
        {
            throw new AppValidationException(_appStrings.MenteeRequestNotPending);
        }

        var existingWithThisMentor = await _mentorshipRepository.GetActiveMentorshipAsync(
            mentorUserId,
            request.MenteeUserId);
        var anyActiveForMentee = await _mentorshipRepository.GetLatestActiveForMenteeAsync(
            request.MenteeUserId);

        if (anyActiveForMentee is not null && existingWithThisMentor is null)
        {
            throw new AppValidationException(_appStrings.MentorshipAcceptConflict);
        }

        if (existingWithThisMentor is null)
        {
            await _mentorshipRepository.CreateMentorshipAsync(
                new Mentorship
                {
                    MentorUserId = mentorUserId,
                    MenteeUserId = request.MenteeUserId,
                    Status = MentorshipStatus.Active,
                    CreatedAtUtc = DateTime.UtcNow
                },
                saveChanges: false);
        }

        request.Status = MenteeRequestStatus.Accepted;
        request.AcceptedAtUtc = DateTime.UtcNow;
        await _menteeRequestRepository.UpdateAsync(request, saveChanges: false);
        await _menteeRequestRepository.CancelPendingForMenteeExceptAsync(
            request.MenteeUserId,
            request.Id,
            saveChanges: false);

        var mentorName = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName);
        await _notificationRepository.AddAsync(
            new Notification
            {
                UserId = request.MenteeUserId,
                Message = string.Format(_appStrings.NotificationRequestAcceptedTemplate, mentorName),
                IsRead = false,
                CreatedAtUtc = DateTime.UtcNow
            },
            saveChanges: false);

        try
        {
            await _menteeRequestRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new AppValidationException(_appStrings.MentorshipAcceptConflict);
        }
    }

    public async Task RejectMenteeRequestAsync(int mentorUserId, int requestId)
    {
        var mentor = await RequireMentorAsync(mentorUserId);
        var request = await _menteeRequestRepository.GetByIdForMentorAsync(requestId, mentorUserId)
            ?? throw new AppValidationException(_appStrings.MenteeRequestNotFound);

        if (request.Status == MenteeRequestStatus.Rejected)
        {
            return;
        }

        if (request.Status != MenteeRequestStatus.Pending)
        {
            throw new AppValidationException(_appStrings.MenteeRequestNotPending);
        }

        request.Status = MenteeRequestStatus.Rejected;
        await _menteeRequestRepository.UpdateAsync(request, saveChanges: false);

        var mentorName = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName);
        await _notificationRepository.AddAsync(
            new Notification
            {
                UserId = request.MenteeUserId,
                Message = string.Format(_appStrings.NotificationRequestRejectedTemplate, mentorName),
                IsRead = false,
                CreatedAtUtc = DateTime.UtcNow
            },
            saveChanges: false);

        await _menteeRequestRepository.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<MentorPendingFeedbackDto>> GetPendingFeedbackAsync(int mentorUserId)
    {
        await RequireMentorAsync(mentorUserId);
        var sessions = await _mentorshipRepository.GetPastSessionsWithoutFeedbackForMentorAsync(
            mentorUserId,
            DateTime.UtcNow);

        return sessions
            .Select(session => new MentorPendingFeedbackDto
            {
                SessionId = session.Id,
                MenteeName = SkillOverlap.FormatFullName(
                    session.Mentorship.Mentee.FirstName,
                    session.Mentorship.Mentee.LastName),
                SessionStartsAtUtc = session.StartsAtUtc
            })
            .ToList();
    }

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
