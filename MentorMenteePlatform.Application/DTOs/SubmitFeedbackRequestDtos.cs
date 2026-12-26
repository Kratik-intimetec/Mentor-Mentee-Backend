namespace MentorMenteePlatform.Application.DTOs;

public class SubmitMentorFeedbackRequestDto
{
    public int MenteeId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
}

public class SubmitMenteeFeedbackRequestDto
{
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
}
