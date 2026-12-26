using System.Security.Claims;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentee/dashboard")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMenteeName)]
public class MenteeDashboardController : ControllerBase
{
    private readonly IMenteeDashboardService _dashboardService;

    public MenteeDashboardController(IMenteeDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<MenteeDashboardSummaryDto>> GetSummary()
    {
        try
        {
            return Ok(await _dashboardService.GetSummaryAsync(GetUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("recommended-mentors")]
    public async Task<ActionResult<IReadOnlyList<RecommendedMentorDto>>> GetRecommendedMentors()
    {
        try
        {
            return Ok(await _dashboardService.GetRecommendedMentorsAsync(GetUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("upcoming-sessions")]
    public async Task<ActionResult<IReadOnlyList<UpcomingSessionDto>>> GetUpcomingSessions()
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
