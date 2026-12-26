namespace MentorMenteePlatform.Application.DTOs;

public class MentorDashboardSummaryDto
{
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int ActiveMenteeCount { get; set; }
    public int SessionsThisWeekCount { get; set; }
    public int PendingRequestCount { get; set; }
    public decimal AverageRating { get; set; }
}

public class MentorUpcomingSessionDto
{
    public int Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string MenteeName { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public string MeetingType { get; set; } = string.Empty;
    public string? MeetingLink { get; set; }
}

public class MentorMenteeRequestDto
{
    public int Id { get; set; }
    public string MenteeName { get; set; } = string.Empty;
    public IReadOnlyList<string> RequestedSkills { get; set; } = [];
}

public class MentorMenteeDto
{
    public int MenteeUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IReadOnlyList<string> Skills { get; set; } = [];
}

public class CreateMentorSessionRequestDto
{
    public string Topic { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public string MeetingType { get; set; } = string.Empty;
    public string? MeetingLink { get; set; }
    public List<int> MenteeUserIds { get; set; } = [];
}

public class RescheduleMentorSessionRequestDto
{
    public string Topic { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public string MeetingType { get; set; } = string.Empty;
    public string? MeetingLink { get; set; }
    public List<int> MenteeUserIds { get; set; } = [];
}

public class MentorSessionDto
{
    public int Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public int DurationMinutes { get; set; }
    public string MeetingType { get; set; } = string.Empty;
    public string? MeetingLink { get; set; }
    public IReadOnlyList<MentorSessionParticipantDto> Participants { get; set; } = [];
}

public class MentorSessionParticipantDto
{
    public int MenteeUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class MentorProfileDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public IReadOnlyList<string> Skills { get; set; } = [];
    public int? YearsOfExperience { get; set; }
    public IReadOnlyList<MentorCertificateSummaryDto> Certificates { get; set; } = [];
}

public class MentorCertificateSummaryDto
{
    public int Id { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}

public class UpdateMentorSkillsRequestDto
{
    public List<string> Skills { get; set; } = [];
    public List<Guid> CertificateUploadIds { get; set; } = [];
}
