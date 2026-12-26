namespace MentorMenteePlatform.Application.DTOs;

public class PendingFeedbackDto
{
    public int SessionId { get; set; }
    public int OtherPersonUserId { get; set; }
    public string OtherPersonName { get; set; } = string.Empty;
}
