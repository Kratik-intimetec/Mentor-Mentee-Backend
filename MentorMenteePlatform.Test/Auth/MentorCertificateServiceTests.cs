using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Application.Services;
using Microsoft.Extensions.Options;
using Moq;

namespace MentorMenteePlatform.Test.Auth;

[TestFixture]
public class MentorCertificateServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IPendingCertificateStore> _pendingStore = null!;
    private Mock<ICertificateVerifier> _verifier = null!;
    private MentorCertificateService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _pendingStore = new Mock<IPendingCertificateStore>();
        _verifier = new Mock<ICertificateVerifier>();
        _service = new MentorCertificateService(
            _pendingStore.Object,
            _verifier.Object,
            _appStrings,
            Options.Create(new MentorOnboardingOptions
            {
                MaxCertificateFileBytes = 5 * 1024 * 1024,
                MaxPendingUploadsPerIp = 10
            }));
    }

    private static MemoryStream CreatePngStream()
    {
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01 };
        return new MemoryStream(bytes);
    }

    [Test]
    public async Task VerifyUploadAsync_ValidCertificate_ReturnsUploadId()
    {
        var uploadId = Guid.NewGuid();
        _pendingStore
            .Setup(x => x.SavePendingAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                "image/png",
                "Python",
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PendingCertificateUpload
            {
                Id = uploadId,
                SkillName = "Python",
                ContentType = "image/png"
            });
        _verifier
            .Setup(x => x.VerifyAsync(
                It.IsAny<Stream>(),
                "image/png",
                "Python",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CertificateVerificationResult
            {
                IsCertificate = true,
                MatchesSkill = true,
                Reason = "ok"
            });

        await using var stream = CreatePngStream();
        var result = await _service.VerifyUploadAsync(stream, "cert.png", stream.Length, "Python");

        Assert.That(result.Verified, Is.True);
        Assert.That(result.UploadId, Is.EqualTo(uploadId));
        _pendingStore.Verify(x => x.MarkVerified(uploadId), Times.Once);
    }

    [Test]
    public void VerifyUploadAsync_WrongSkill_ThrowsIncorrectCertificate()
    {
        var uploadId = Guid.NewGuid();
        _pendingStore
            .Setup(x => x.SavePendingAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PendingCertificateUpload { Id = uploadId, SkillName = "Python" });
        _verifier
            .Setup(x => x.VerifyAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CertificateVerificationResult
            {
                IsCertificate = true,
                MatchesSkill = false,
                Reason = "wrong skill"
            });

        using var stream = CreatePngStream();
        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => _service.VerifyUploadAsync(stream, "cert.png", stream.Length, "Python"));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.IncorrectCertificate));
        _pendingStore.Verify(x => x.Delete(uploadId), Times.Once);
    }

    [Test]
    public void VerifyUploadAsync_NotCertificate_ThrowsIncorrectCertificate()
    {
        var uploadId = Guid.NewGuid();
        _pendingStore
            .Setup(x => x.SavePendingAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PendingCertificateUpload { Id = uploadId, SkillName = "Python" });
        _verifier
            .Setup(x => x.VerifyAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CertificateVerificationResult
            {
                IsCertificate = false,
                MatchesSkill = false,
                Reason = "not a cert"
            });

        using var stream = CreatePngStream();
        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => _service.VerifyUploadAsync(stream, "cert.png", stream.Length, "Python"));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.IncorrectCertificate));
    }

    [Test]
    public void VerifyUploadAsync_GeminiFailure_ThrowsUnavailable()
    {
        var uploadId = Guid.NewGuid();
        _pendingStore
            .Setup(x => x.SavePendingAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PendingCertificateUpload { Id = uploadId, SkillName = "Python" });
        _verifier
            .Setup(x => x.VerifyAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gemini down"));

        using var stream = CreatePngStream();
        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => _service.VerifyUploadAsync(stream, "cert.png", stream.Length, "Python"));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.CertificateVerificationUnavailable));
        _pendingStore.Verify(x => x.Delete(uploadId), Times.Once);
    }

    [Test]
    public void VerifyUploadAsync_BadFileType_ThrowsValidation()
    {
        using var stream = new MemoryStream([0x00, 0x01, 0x02, 0x03]);
        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => _service.VerifyUploadAsync(stream, "notes.txt", stream.Length, "Python"));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.InvalidCertificateFile));
        _pendingStore.Verify(
            x => x.SavePendingAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public void VerifyUploadAsync_OversizedFile_ThrowsValidation()
    {
        using var stream = CreatePngStream();
        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => _service.VerifyUploadAsync(stream, "cert.png", 6 * 1024 * 1024, "Python"));

        Assert.That(ex!.Message, Is.EqualTo(_appStrings.CertificateFileTooLarge));
    }
}
