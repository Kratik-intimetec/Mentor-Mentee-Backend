namespace MentorMenteePlatform.Application.DTOs;

public class FeedbackHistoryDto
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public string OtherPersonName { get; set; } = string.Empty;
    public string SessionTopic { get; set; } = string.Empty;
    public DateTime SessionDateUtc { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime SubmittedAtUtc { get; set; }
}
