using MentorMenteePlatform.Domain.Enums;

namespace MentorMenteePlatform.Domain.Entities;

public class Session
{
    public int Id { get; set; }
    public int MentorId { get; set; }
    public User Mentor { get; set; } = null!;
    public string Topic { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public int DurationMinutes { get; set; }
    public MeetingType MeetingType { get; set; }
    public string? MeetingLink { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<SessionParticipant> Participants { get; set; } = new List<SessionParticipant>();
}
