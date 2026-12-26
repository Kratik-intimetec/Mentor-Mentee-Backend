using MentorMenteePlatform.Domain.Enums;

namespace MentorMenteePlatform.Domain.Entities;

public class MenteeRequest
{
    public int Id { get; set; }
    public int MentorUserId { get; set; }
    public User Mentor { get; set; } = null!;
    public int MenteeUserId { get; set; }
    public User Mentee { get; set; } = null!;
    public string RequestedSkills { get; set; } = string.Empty;
    public MenteeRequestStatus Status { get; set; } = MenteeRequestStatus.Pending;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
}
