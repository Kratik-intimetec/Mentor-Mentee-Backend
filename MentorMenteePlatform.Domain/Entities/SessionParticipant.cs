namespace MentorMenteePlatform.Domain.Entities;

public class SessionParticipant
{
    public int SessionId { get; set; }
    public Session Session { get; set; } = null!;
    public int MenteeId { get; set; }
    public User Mentee { get; set; } = null!;
}
