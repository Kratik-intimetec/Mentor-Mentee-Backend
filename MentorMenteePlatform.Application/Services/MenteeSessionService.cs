using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Services;

public class MenteeSessionService : IMenteeSessionService
{
    private readonly IUserRepository _userRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly IAppStrings _appStrings;

    public MenteeSessionService(
        IUserRepository userRepository,
        ISessionRepository sessionRepository,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _appStrings = appStrings;
    }

    public async Task<IReadOnlyList<MenteeSessionDto>> GetUpcomingSessionsAsync(
        int menteeUserId,
        int? take)
    {
        await RequireMenteeAsync(menteeUserId);
        var sessions = await _sessionRepository.GetUpcomingForMenteeAsync(
            menteeUserId,
            DateTime.UtcNow,
            take);

        return sessions
            .Select(session => new MenteeSessionDto
            {
                Id = session.Id,
                Topic = session.Topic,
                StartTimeUtc = session.StartTimeUtc,
                DurationMinutes = session.DurationMinutes,
                MeetingType = session.MeetingType.ToString(),
                MeetingLink = session.MeetingLink,
                MentorName = SkillOverlap.FormatFullName(
                    session.Mentor.FirstName,
                    session.Mentor.LastName)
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
