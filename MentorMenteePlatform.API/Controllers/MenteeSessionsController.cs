using System.Security.Claims;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentee/sessions")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMenteeName)]
public class MenteeSessionsController : ControllerBase
{
    private readonly IMenteeSessionService _sessionService;
    private readonly IFeedbackHistoryService _feedbackService;

    public MenteeSessionsController(
        IMenteeSessionService sessionService,
        IFeedbackHistoryService feedbackService)
    {
        _sessionService = sessionService;
        _feedbackService = feedbackService;
    }

    [HttpGet("upcoming")]
    public async Task<ActionResult<IReadOnlyList<MenteeSessionDto>>> GetUpcoming([FromQuery] int? take = null)
    {
        try
        {
            return Ok(await _sessionService.GetUpcomingSessionsAsync(GetUserId(), take));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPost("{sessionId:int}/feedback")]
    public async Task<IActionResult> SubmitFeedback(
        int sessionId,
        [FromBody] SubmitMenteeFeedbackRequestDto request)
    {
        try
        {
            await _feedbackService.SubmitMenteeFeedbackAsync(GetUserId(), sessionId, request);
            return Ok();
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new LoginErrorResponseDto { Message = ex.Message });
        }
        catch (ForbiddenException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new LoginErrorResponseDto { Message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new LoginErrorResponseDto { Message = ex.Message });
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
