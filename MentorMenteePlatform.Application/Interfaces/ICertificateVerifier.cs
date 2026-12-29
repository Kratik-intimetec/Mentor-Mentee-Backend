using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface ICertificateVerifier
{
    Task<CertificateVerificationResult> VerifyAsync(
        Stream fileContent,
        string contentType,
        string skillName,
        CancellationToken cancellationToken = default);
}
