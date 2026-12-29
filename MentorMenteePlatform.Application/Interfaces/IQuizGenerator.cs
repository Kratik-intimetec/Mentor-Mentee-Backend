using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IQuizGenerator
{
    Task<IReadOnlyList<GeneratedQuizQuestion>> GenerateAsync(
        IReadOnlyList<string> skillNames,
        CancellationToken cancellationToken = default);
}
