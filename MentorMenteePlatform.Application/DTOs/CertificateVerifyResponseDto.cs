namespace MentorMenteePlatform.Application.DTOs;

public class CertificateVerifyResponseDto
{
    public Guid UploadId { get; set; }
    public bool Verified { get; set; }
    public string Message { get; set; } = string.Empty;
}
