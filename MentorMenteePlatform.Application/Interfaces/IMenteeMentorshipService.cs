using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMenteeMentorshipService
{
    Task<IReadOnlyList<MentorDirectoryItemDto>> GetMentorsAsync(int menteeUserId);

    Task<MentorshipRequestCreatedDto> CreateRequestAsync(int menteeUserId, CreateMentorshipRequestDto request);
}
