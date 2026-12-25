using System.Security.Claims;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor/dashboard")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMentorName)]
public class MentorDashboardController : ControllerBase
{
    private readonly IMentorDashboardService _dashboardService;

    public MentorDashboardController(IMentorDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<MentorDashboardSummaryDto>> GetSummary(
        [FromQuery] int timeZoneOffsetMinutes = 0)
    {
        try
        {
            return Ok(await _dashboardService.GetSummaryAsync(GetUserId(), timeZoneOffsetMinutes));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("upcoming-sessions")]
    public async Task<ActionResult<IReadOnlyList<MentorUpcomingSessionDto>>> GetUpcomingSessions()
    {
        try
        {
            return Ok(await _dashboardService.GetUpcomingSessionsAsync(GetUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("mentee-requests")]
    public async Task<ActionResult<IReadOnlyList<MentorMenteeRequestDto>>> GetMenteeRequests()
    {
        try
        {
            return Ok(await _dashboardService.GetMenteeRequestsAsync(GetUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("pending-feedback")]
    public async Task<ActionResult<IReadOnlyList<MentorPendingFeedbackDto>>> GetPendingFeedback()
    {
        try
        {
            return Ok(await _dashboardService.GetPendingFeedbackAsync(GetUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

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
