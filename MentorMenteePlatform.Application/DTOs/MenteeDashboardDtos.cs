namespace MentorMenteePlatform.Application.DTOs;

public class MenteeDashboardSummaryDto
{
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int UpcomingSessionCount { get; set; }
    public string? CurrentMentorName { get; set; }
}

public class RecommendedMentorDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public IReadOnlyList<string> Skills { get; set; } = [];
    public int? YearsOfExperience { get; set; }
    public decimal Rating { get; set; }
}

public class MentorDirectoryItemDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public IReadOnlyList<string> Skills { get; set; } = [];
    public int? YearsOfExperience { get; set; }
    public decimal Rating { get; set; }
    public string RequestState { get; set; } = string.Empty;
    public bool CanSendRequest { get; set; }
}

public class CreateMentorshipRequestDto
{
    public int MentorUserId { get; set; }
}

public class MentorshipRequestCreatedDto
{
    public int RequestId { get; set; }
    public string RequestState { get; set; } = string.Empty;
}

public class NotificationDto
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class MenteeSessionDto
{
    public int Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public int DurationMinutes { get; set; }
    public string MeetingType { get; set; } = string.Empty;
    public string? MeetingLink { get; set; }
    public string MentorName { get; set; } = string.Empty;
}

public class UpcomingSessionDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public string MentorName { get; set; } = string.Empty;
    public string? MeetingLink { get; set; }
    public string MeetingType { get; set; } = string.Empty;
}

public class MenteeProfileDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public IReadOnlyList<SkillDto> Skills { get; set; } = [];
}

public class UpdateMenteeSkillsRequestDto
{
    public List<int> SkillIds { get; set; } = [];
}
