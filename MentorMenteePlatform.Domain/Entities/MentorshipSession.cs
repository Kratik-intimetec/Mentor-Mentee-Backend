namespace MentorMenteePlatform.Domain.Entities;

public class MentorshipSession
{
    public int Id { get; set; }
    public int MentorshipId { get; set; }
    public Mentorship Mentorship { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public string? MeetingLink { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
