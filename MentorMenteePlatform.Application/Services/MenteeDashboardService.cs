using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Application.Services;

public class MenteeDashboardService : IMenteeDashboardService
{
    private readonly IUserRepository _userRepository;
    private readonly IMentorshipRepository _mentorshipRepository;
    private readonly IAppStrings _appStrings;

    public MenteeDashboardService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _mentorshipRepository = mentorshipRepository;
        _appStrings = appStrings;
    }

    public async Task<MenteeDashboardSummaryDto> GetSummaryAsync(int menteeUserId)
    {
        var mentee = await RequireMenteeAsync(menteeUserId);
        var utcNow = DateTime.UtcNow;
        var upcomingCount = await _mentorshipRepository.CountUpcomingSessionsForMenteeAsync(menteeUserId, utcNow);
        var activeMentorship = await _mentorshipRepository.GetLatestActiveForMenteeAsync(menteeUserId);

        string? currentMentorName = null;
        if (activeMentorship?.Mentor is not null)
        {
            currentMentorName = SkillOverlap.FormatFullName(
                activeMentorship.Mentor.FirstName,
                activeMentorship.Mentor.LastName);
        }

        return new MenteeDashboardSummaryDto
        {
            Name = SkillOverlap.FormatFullName(mentee.FirstName, mentee.LastName),
            Role = _appStrings.RoleMentee,
            UpcomingSessionCount = upcomingCount,
            CurrentMentorName = currentMentorName
        };
    }

    public async Task<IReadOnlyList<RecommendedMentorDto>> GetRecommendedMentorsAsync(int menteeUserId)
    {
        var mentee = await RequireMenteeAsync(menteeUserId);
        var mentors = await _userRepository.GetActiveMentorsAsync(_appStrings.RoleMentor);

        return mentors
            .Where(mentor => mentor.Id != menteeUserId)
            .Where(mentor => SkillOverlap.SharesAnySkill(mentee.Skills, mentor.Skills))
            .Select(mentor => new RecommendedMentorDto
            {
                UserId = mentor.Id,
                Name = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName),
                Skills = SkillOverlap.ParseSkillNames(mentor.Skills),
                YearsOfExperience = mentor.YearsOfExperience
            })
            .ToList();
    }

    public async Task<IReadOnlyList<UpcomingSessionDto>> GetUpcomingSessionsAsync(int menteeUserId)
    {
        await RequireMenteeAsync(menteeUserId);
        var sessions = await _mentorshipRepository.GetUpcomingSessionsForMenteeAsync(
            menteeUserId,
            DateTime.UtcNow);

        return sessions
            .Select(session => new UpcomingSessionDto
            {
                Id = session.Id,
                Title = session.Title,
                StartsAtUtc = session.StartsAtUtc,
                DurationMinutes = session.DurationMinutes,
                MentorName = SkillOverlap.FormatFullName(
                    session.Mentorship.Mentor.FirstName,
                    session.Mentorship.Mentor.LastName),
                MeetingLink = string.IsNullOrWhiteSpace(session.MeetingLink)
                    ? null
                    : session.MeetingLink.Trim()
            })
            .ToList();
    }

    private async Task<Domain.Entities.User> RequireMenteeAsync(int menteeUserId)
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
