namespace MentorMenteePlatform.Domain.Entities;

public class SessionFeedback
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public MentorshipSession Session { get; set; } = null!;
    public int MentorUserId { get; set; }
    public User Mentor { get; set; } = null!;
    public DateTime CreatedAtUtc { get; set; }
}
