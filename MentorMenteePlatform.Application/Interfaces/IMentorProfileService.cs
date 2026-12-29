using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorProfileService
{
    Task<MentorProfileDto> GetProfileAsync(int mentorUserId);

    Task<MentorProfileDto> UpdateSkillsAsync(int mentorUserId, UpdateMentorSkillsRequestDto request);

    Task<(Stream Content, string ContentType, string FileName)?> GetCertificateAsync(
        int mentorUserId,
        int certificateId);
}
