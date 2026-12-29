using System.Security.Claims;
using MentorMenteePlatform.API.Extensions;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor/feedback")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMentorName)]
public class MentorFeedbackController : ControllerBase
{
    private readonly IFeedbackHistoryService _feedbackHistoryService;

    public MentorFeedbackController(IFeedbackHistoryService feedbackHistoryService)
    {
        _feedbackHistoryService = feedbackHistoryService;
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<FeedbackHistoryDto>>> GetHistory() =>
        Ok(await _feedbackHistoryService.GetHistoryAsync(User.GetRequiredUserId()));

    [HttpGet("pending")]
    public async Task<ActionResult<IReadOnlyList<PendingFeedbackDto>>> GetPending() =>
        Ok(await _feedbackHistoryService.GetPendingForMentorAsync(User.GetRequiredUserId()));
}
