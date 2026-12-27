using System.Security.Claims;
using MentorMenteePlatform.API.Extensions;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor/sessions")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMentorName)]
public class MentorSessionsController : ControllerBase
{
    private readonly IMentorSessionService _sessionService;
    private readonly IFeedbackHistoryService _feedbackService;

    public MentorSessionsController(
        IMentorSessionService sessionService,
        IFeedbackHistoryService feedbackService)
    {
        _sessionService = sessionService;
        _feedbackService = feedbackService;
    }

    [HttpPost]
    public async Task<ActionResult<MentorSessionDto>> Create([FromBody] CreateMentorSessionRequestDto request)
    {
        try
        {
            var created = await _sessionService.CreateSessionAsync(User.GetRequiredUserId(), request);
            return Ok(created);
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("upcoming")]
    public async Task<ActionResult<IReadOnlyList<MentorSessionDto>>> GetUpcoming()
    {
        try
        {
            return Ok(await _sessionService.GetUpcomingSessionsAsync(User.GetRequiredUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("{sessionId:int}")]
    public async Task<ActionResult<MentorSessionDto>> GetById(int sessionId)
    {
        try
        {
            return Ok(await _sessionService.GetSessionAsync(User.GetRequiredUserId(), sessionId));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPut("{sessionId:int}")]
    public async Task<ActionResult<MentorSessionDto>> Reschedule(
        int sessionId,
        [FromBody] RescheduleMentorSessionRequestDto request)
    {
        try
        {
            var updated = await _sessionService.RescheduleSessionAsync(User.GetRequiredUserId(), sessionId, request);
            return Ok(updated);
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new LoginErrorResponseDto { Message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPost("{sessionId:int}/feedback")]
    public async Task<IActionResult> SubmitFeedback(
        int sessionId,
        [FromBody] SubmitMentorFeedbackRequestDto request)
    {
        try
        {
            await _feedbackService.SubmitMentorFeedbackAsync(User.GetRequiredUserId(), sessionId, request);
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
}
