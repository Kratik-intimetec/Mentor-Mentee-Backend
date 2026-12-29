namespace MentorMenteePlatform.Application.Models;

public class PendingCertificateUpload
{
    public Guid Id { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public string TempFilePath { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public bool IsConsumed { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string ClientIp { get; set; } = string.Empty;
}
