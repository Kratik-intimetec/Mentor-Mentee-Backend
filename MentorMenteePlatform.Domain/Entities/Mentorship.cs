using MentorMenteePlatform.Domain.Enums;

namespace MentorMenteePlatform.Domain.Entities;

public class Mentorship
{
    public int Id { get; set; }
    public int MenteeUserId { get; set; }
    public User Mentee { get; set; } = null!;
    public int MentorUserId { get; set; }
    public User Mentor { get; set; } = null!;
    public MentorshipStatus Status { get; set; } = MentorshipStatus.Active;
    public DateTime CreatedAtUtc { get; set; }

    public ICollection<MentorshipSession> Sessions { get; set; } = new List<MentorshipSession>();
}
