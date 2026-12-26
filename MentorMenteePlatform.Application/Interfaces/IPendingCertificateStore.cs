using MentorMenteePlatform.Application.Models;

namespace MentorMenteePlatform.Application.Interfaces;

public interface IPendingCertificateStore
{
    Task<PendingCertificateUpload> SavePendingAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string skillName,
        CancellationToken cancellationToken = default);

    PendingCertificateUpload? Get(Guid uploadId);

    void MarkVerified(Guid uploadId);

    void MarkConsumed(Guid uploadId);

    Task<string> PromoteToPermanentAsync(Guid uploadId, CancellationToken cancellationToken = default);

    void Delete(Guid uploadId);
}
