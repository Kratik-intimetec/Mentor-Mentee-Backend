namespace MentorMenteePlatform.Application.DTOs;

public sealed class CertificateVerificationResult
{
    public bool IsCertificate { get; init; }
    public bool MatchesSkill { get; init; }
    public string Reason { get; init; } = string.Empty;

    public bool IsAccepted => IsCertificate && MatchesSkill;
}
