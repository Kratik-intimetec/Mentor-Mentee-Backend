using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMenteeProfileService
{
    Task<MenteeProfileDto> GetProfileAsync(int menteeUserId);

    Task<MenteeProfileDto> UpdateSkillsAsync(int menteeUserId, UpdateMenteeSkillsRequestDto request);
}
