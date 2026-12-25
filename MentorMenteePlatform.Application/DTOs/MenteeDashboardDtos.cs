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
}

public class UpcomingSessionDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public string MentorName { get; set; } = string.Empty;
    public string? MeetingLink { get; set; }
}

public class MenteeProfileDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public IReadOnlyList<SkillDto> Skills { get; set; } = [];
}

public class UpdateMenteeSkillsRequestDto
{
    public List<int> SkillIds { get; set; } = [];
}
