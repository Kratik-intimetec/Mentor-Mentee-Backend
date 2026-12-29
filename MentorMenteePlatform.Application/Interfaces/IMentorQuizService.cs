using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorQuizService
{
    Task<MentorQuizResponseDto> GetOrCreateQuizAsync(int userId, CancellationToken cancellationToken = default);

    Task<MentorQuizSubmitResponseDto> SubmitAsync(
        int userId,
        MentorQuizSubmitRequestDto request,
        CancellationToken cancellationToken = default);

    Task DeleteFailedRegistrationAsync(int userId, CancellationToken cancellationToken = default);
}
