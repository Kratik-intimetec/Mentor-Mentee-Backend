using System.Security.Claims;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentee/feedback")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMenteeName)]
public class MenteeFeedbackController : ControllerBase
{
    private readonly IFeedbackHistoryService _feedbackHistoryService;

    public MenteeFeedbackController(IFeedbackHistoryService feedbackHistoryService)
    {
        _feedbackHistoryService = feedbackHistoryService;
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<FeedbackHistoryDto>>> GetHistory() =>
        Ok(await _feedbackHistoryService.GetHistoryAsync(GetUserId()));

    [HttpGet("pending")]
    public async Task<ActionResult<IReadOnlyList<PendingFeedbackDto>>> GetPending() =>
        Ok(await _feedbackHistoryService.GetPendingForMenteeAsync(GetUserId()));

    private int GetUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            throw new UnauthorizedAccessException();
        }

        return userId;
    }
}
