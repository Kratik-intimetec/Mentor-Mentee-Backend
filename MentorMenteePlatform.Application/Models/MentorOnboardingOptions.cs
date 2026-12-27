namespace MentorMenteePlatform.Application.Models;

public class MentorOnboardingOptions
{
    public const string SectionName = "MentorOnboarding";

    public int MinYearsOfExperienceExclusive { get; set; } = 5;
    public long MaxCertificateFileBytes { get; set; } = 5 * 1024 * 1024;
    public int PendingUploadRetentionMinutes { get; set; } = 60;
    public int MaxPendingUploadsPerIp { get; set; } = 10;
    public string PendingStoragePath { get; set; } = "App_Data/pending-certificates";
    public string CertificateStoragePath { get; set; } = "App_Data/mentor-certificates";
}
