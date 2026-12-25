using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Services;

public class MenteeDashboardService : IMenteeDashboardService
{
    private readonly IUserRepository _userRepository;
    private readonly IMentorshipRepository _mentorshipRepository;
    private readonly IAppStrings _appStrings;
    private readonly Func<int, int> _pickRandomIndex;

    public MenteeDashboardService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        IAppStrings appStrings)
        : this(userRepository, mentorshipRepository, appStrings, count => Random.Shared.Next(count))
    {
    }

    public MenteeDashboardService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        IAppStrings appStrings,
        Func<int, int> pickRandomIndex)
    {
        _userRepository = userRepository;
        _mentorshipRepository = mentorshipRepository;
        _appStrings = appStrings;
        _pickRandomIndex = pickRandomIndex;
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
        var mentors = (await _userRepository.GetActiveMentorsAsync(_appStrings.RoleMentor))
            .Where(mentor => mentor.Id != menteeUserId)
            .ToList();

        var rankedMatches = mentors
            .Select(mentor => new
            {
                Mentor = mentor,
                MatchCount = SkillOverlap.CountMatchingSkills(mentee.Skills, mentor.Skills)
            })
            .Where(item => item.MatchCount > 0)
            .OrderByDescending(item => item.MatchCount)
            .ThenBy(item => item.Mentor.FirstName)
            .ThenBy(item => item.Mentor.LastName)
            .Take(_appStrings.RecommendedMentorsMax)
            .Select(item => MapRecommended(item.Mentor))
            .ToList();

        if (rankedMatches.Count > 0)
        {
            return rankedMatches;
        }

        if (mentors.Count == 0)
        {
            return [];
        }

        var randomMentor = mentors[_pickRandomIndex(mentors.Count)];
        return [MapRecommended(randomMentor)];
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

    private RecommendedMentorDto MapRecommended(User mentor) =>
        new()
        {
            UserId = mentor.Id,
            Name = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName),
            Skills = SkillOverlap.ParseSkillNames(mentor.Skills),
            YearsOfExperience = mentor.YearsOfExperience,
            Rating = _appStrings.DefaultMentorStarRating
        };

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
