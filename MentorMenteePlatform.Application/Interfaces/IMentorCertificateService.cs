using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IMentorCertificateService
{
    Task<CertificateVerifyResponseDto> VerifyUploadAsync(
        Stream fileContent,
        string originalFileName,
        long fileLength,
        string skillName,
        string? clientIp = null,
        CancellationToken cancellationToken = default);
}
