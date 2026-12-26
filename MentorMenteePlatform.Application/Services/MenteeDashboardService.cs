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
    private readonly ISessionRepository _sessionRepository;
    private readonly IMentorRatingService _mentorRatingService;
    private readonly IAppStrings _appStrings;
    private readonly Func<int, int> _pickRandomIndex;

    public MenteeDashboardService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        ISessionRepository sessionRepository,
        IMentorRatingService mentorRatingService,
        IAppStrings appStrings)
        : this(
            userRepository,
            mentorshipRepository,
            sessionRepository,
            mentorRatingService,
            appStrings,
            count => Random.Shared.Next(count))
    {
    }

    public MenteeDashboardService(
        IUserRepository userRepository,
        IMentorshipRepository mentorshipRepository,
        ISessionRepository sessionRepository,
        IMentorRatingService mentorRatingService,
        IAppStrings appStrings,
        Func<int, int> pickRandomIndex)
    {
        _userRepository = userRepository;
        _mentorshipRepository = mentorshipRepository;
        _sessionRepository = sessionRepository;
        _mentorRatingService = mentorRatingService;
        _appStrings = appStrings;
        _pickRandomIndex = pickRandomIndex;
    }

    public async Task<MenteeDashboardSummaryDto> GetSummaryAsync(int menteeUserId)
    {
        var mentee = await RequireMenteeAsync(menteeUserId);
        var utcNow = DateTime.UtcNow;
        var upcomingCount = (await _sessionRepository.GetUpcomingForMenteeAsync(menteeUserId, utcNow, null))
            .Count;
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

        var rankedMentors = mentors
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
            .Select(item => item.Mentor)
            .ToList();

        if (rankedMentors.Count > 0)
        {
            return await MapRecommendedAsync(rankedMentors);
        }

        if (mentors.Count == 0)
        {
            return [];
        }

        var randomMentor = mentors[_pickRandomIndex(mentors.Count)];
        return await MapRecommendedAsync([randomMentor]);
    }

    public async Task<IReadOnlyList<UpcomingSessionDto>> GetUpcomingSessionsAsync(int menteeUserId)
    {
        await RequireMenteeAsync(menteeUserId);
        var sessions = await _sessionRepository.GetUpcomingForMenteeAsync(
            menteeUserId,
            DateTime.UtcNow,
            take: 1);

        return sessions
            .Select(session => new UpcomingSessionDto
            {
                Id = session.Id,
                Title = session.Topic,
                StartsAtUtc = session.StartTimeUtc,
                DurationMinutes = session.DurationMinutes,
                MentorName = SkillOverlap.FormatFullName(
                    session.Mentor.FirstName,
                    session.Mentor.LastName),
                MeetingLink = string.IsNullOrWhiteSpace(session.MeetingLink)
                    ? null
                    : session.MeetingLink.Trim(),
                MeetingType = session.MeetingType.ToString()
            })
            .ToList();
    }

    private async Task<IReadOnlyList<RecommendedMentorDto>> MapRecommendedAsync(
        IReadOnlyList<User> mentors)
    {
        var ratings = await _mentorRatingService.GetAverageRatingsAsync(
            mentors.Select(m => m.Id).ToList());

        return mentors
            .Select(mentor => new RecommendedMentorDto
            {
                UserId = mentor.Id,
                Name = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName),
                Skills = SkillOverlap.ParseSkillNames(mentor.Skills),
                YearsOfExperience = mentor.YearsOfExperience,
                Rating = ratings[mentor.Id]
            })
            .ToList();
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
