using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MentorMenteePlatform.Application.Services;

public class MenteeMentorshipService : IMenteeMentorshipService
{
    private readonly IUserRepository _userRepository;
    private readonly IMentorshipRepository _mentorshipRepository;
    private readonly IMenteeRequestRepository _menteeRequestRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IMentorRatingService _mentorRatingService;
    private readonly IAppStrings _appStrings;

    public MenteeMentorshipService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        IMenteeRequestRepository menteeRequestRepository,
        INotificationRepository notificationRepository,
        IMentorRatingService mentorRatingService,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _mentorshipRepository = mentorshipRepository;
        _menteeRequestRepository = menteeRequestRepository;
        _notificationRepository = notificationRepository;
        _mentorRatingService = mentorRatingService;
        _appStrings = appStrings;
    }

    public async Task<IReadOnlyList<MentorDirectoryItemDto>> GetMentorsAsync(int menteeUserId)
    {
        var mentee = await RequireMenteeAsync(menteeUserId);
        var mentors = (await _userRepository.GetActiveMentorsAsync(_appStrings.RoleMentor))
            .Where(mentor => mentor.Id != menteeUserId)
            .ToList();

        var matching = mentors
            .Where(mentor => SkillOverlap.SharesAnySkill(mentee.Skills, mentor.Skills))
            .OrderByDescending(mentor => SkillOverlap.CountMatchingSkills(mentee.Skills, mentor.Skills))
            .ThenBy(mentor => mentor.FirstName)
            .ThenBy(mentor => mentor.LastName)
            .ToList();

        var listed = matching.Count > 0
            ? matching
            : mentors.OrderBy(m => m.FirstName).ThenBy(m => m.LastName).ToList();

        var activeMentorship = await _mentorshipRepository.GetLatestActiveForMenteeAsync(menteeUserId);
        var pending = await _menteeRequestRepository.GetPendingForMenteeAsync(menteeUserId);
        var pendingMentorIds = pending.Select(r => r.MentorUserId).ToHashSet();
        var hasActiveMentor = activeMentorship is not null;
        var ratings = await _mentorRatingService.GetAverageRatingsAsync(
            listed.Select(m => m.Id).ToList());

        return listed
            .Select(mentor =>
            {
                var isYourMentor = activeMentorship?.MentorUserId == mentor.Id;
                var isPending = pendingMentorIds.Contains(mentor.Id);
                var requestState = isYourMentor
                    ? AppStrings.MentorRequestStateYourMentor
                    : isPending
                        ? AppStrings.MentorRequestStatePending
                        : AppStrings.MentorRequestStateNone;

                return new MentorDirectoryItemDto
                {
                    UserId = mentor.Id,
                    Name = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName),
                    Skills = SkillOverlap.ParseSkillNames(mentor.Skills),
                    YearsOfExperience = mentor.YearsOfExperience,
                    Rating = ratings[mentor.Id],
                    RequestState = requestState,
                    CanSendRequest = !hasActiveMentor && !isPending && !isYourMentor
                };
            })
            .ToList();
    }

    public async Task<MentorshipRequestCreatedDto> CreateRequestAsync(
        int menteeUserId,
        CreateMentorshipRequestDto request)
    {
        if (request.MentorUserId <= 0)
        {
            throw new AppValidationException(_appStrings.MentorUserIdRequired);
        }

        var mentee = await RequireMenteeAsync(menteeUserId);
        if (request.MentorUserId == menteeUserId)
        {
            throw new AppValidationException(_appStrings.MentorshipRequestTargetInvalid);
        }

        var activeMentorship = await _mentorshipRepository.GetLatestActiveForMenteeAsync(menteeUserId);
        if (activeMentorship is not null)
        {
            throw new AppValidationException(_appStrings.MentorshipAlreadyMatched);
        }

        var mentor = await _userRepository.GetByIdAsync(request.MentorUserId)
            ?? throw new AppValidationException(_appStrings.MentorshipRequestTargetInvalid);

        if (mentor.Status != UserStatus.Active
            || !mentor.UserRoles.Any(ur =>
                string.Equals(ur.Role.Name, _appStrings.RoleMentor, StringComparison.Ordinal)))
        {
            throw new AppValidationException(_appStrings.MentorshipRequestTargetInvalid);
        }

        var existingPending = await _menteeRequestRepository.GetPendingPairAsync(
            menteeUserId,
            request.MentorUserId);
        if (existingPending is not null)
        {
            throw new AppValidationException(_appStrings.MentorshipRequestDuplicate);
        }

        var menteeRequest = new MenteeRequest
        {
            MenteeUserId = menteeUserId,
            MentorUserId = request.MentorUserId,
            RequestedSkills = mentee.Skills,
            Status = MenteeRequestStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        var menteeName = SkillOverlap.FormatFullName(mentee.FirstName, mentee.LastName);
        var notification = new Notification
        {
            UserId = request.MentorUserId,
            Message = string.Format(_appStrings.NotificationNewRequestTemplate, menteeName),
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        try
        {
            await _menteeRequestRepository.AddAsync(menteeRequest, saveChanges: false);
            await _notificationRepository.AddAsync(notification, saveChanges: false);
            await _menteeRequestRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new AppValidationException(_appStrings.MentorshipRequestDuplicate);
        }

        return new MentorshipRequestCreatedDto
        {
            RequestId = menteeRequest.Id,
            RequestState = AppStrings.MentorRequestStatePending
        };
    }

    private async Task<User> RequireMenteeAsync(int menteeUserId)
    {
        var user = await _userRepository.GetByIdAsync(menteeUserId)
            ?? throw new AppValidationException(_appStrings.MenteeNotFound);

        var roleName = user.UserRoles.FirstOrDefault()?.Role.Name ?? string.Empty;
        if (!string.Equals(roleName, _appStrings.RoleMentee, StringComparison.Ordinal))
        {
            throw new AppValidationException(_appStrings.MenteeRoleRequired);
        }

        return user;
    }
}
