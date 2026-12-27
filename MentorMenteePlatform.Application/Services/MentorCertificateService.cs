using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using Microsoft.Extensions.Options;

namespace MentorMenteePlatform.Application.Services;

public class MentorCertificateService : IMentorCertificateService
{
    private readonly IPendingCertificateStore _pendingCertificateStore;
    private readonly ICertificateVerifier _certificateVerifier;
    private readonly IAppStrings _appStrings;
    private readonly MentorOnboardingOptions _options;

    public MentorCertificateService(
        IPendingCertificateStore pendingCertificateStore,
        ICertificateVerifier certificateVerifier,
        IAppStrings appStrings,
        IOptions<MentorOnboardingOptions> options)
    {
        _pendingCertificateStore = pendingCertificateStore;
        _certificateVerifier = certificateVerifier;
        _appStrings = appStrings;
        _options = options.Value;
    }

    public async Task<CertificateVerifyResponseDto> VerifyUploadAsync(
        Stream fileContent,
        string originalFileName,
        long fileLength,
        string skillName,
        string? clientIp = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedSkill = SkillNameNormalizer.Normalize(skillName);
        if (string.IsNullOrWhiteSpace(normalizedSkill))
        {
            throw new AppValidationException(_appStrings.MentorSkillsRequired);
        }

        if (fileLength <= 0 || fileLength > _options.MaxCertificateFileBytes)
        {
            throw new AppValidationException(_appStrings.CertificateFileTooLarge);
        }

        if (!string.IsNullOrWhiteSpace(clientIp)
            && _pendingCertificateStore.CountActivePendingForIp(clientIp) >= _options.MaxPendingUploadsPerIp)
        {
            throw new AppValidationException(_appStrings.PendingUploadLimitExceeded);
        }

        await using var buffered = new MemoryStream();
        await fileContent.CopyToAsync(buffered, cancellationToken);
        buffered.Position = 0;

        var header = new byte[8];
        var read = await buffered.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        buffered.Position = 0;

        if (!CertificateFileValidator.TryDetectContentType(header.AsSpan(0, read), out var contentType))
        {
            throw new AppValidationException(_appStrings.InvalidCertificateFile);
        }

        var pending = await _pendingCertificateStore.SavePendingAsync(
            buffered,
            originalFileName,
            contentType,
            normalizedSkill,
            clientIp,
            cancellationToken);

        buffered.Position = 0;

        CertificateVerificationResult verification;
        try
        {
            verification = await _certificateVerifier.VerifyAsync(
                buffered,
                contentType,
                normalizedSkill,
                cancellationToken);
        }
        catch (Exception)
        {
            _pendingCertificateStore.Delete(pending.Id);
            throw new AppValidationException(_appStrings.CertificateVerificationUnavailable);
        }

        if (!verification.IsAccepted)
        {
            _pendingCertificateStore.Delete(pending.Id);
            throw new AppValidationException(_appStrings.IncorrectCertificate);
        }

        _pendingCertificateStore.MarkVerified(pending.Id);

        return new CertificateVerifyResponseDto
        {
            UploadId = pending.Id,
            Verified = true,
            Message = string.Empty
        };
    }
}
