using System.Security.Claims;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor-quiz")]
[Authorize(Policy = "QuizOnly")]
public class MentorQuizController : ControllerBase
{
    private readonly IMentorQuizService _mentorQuizService;

    public MentorQuizController(IMentorQuizService mentorQuizService)
    {
        _mentorQuizService = mentorQuizService;
    }

    [HttpPost]
    public async Task<ActionResult<MentorQuizResponseDto>> CreateOrGet(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mentorQuizService.GetOrCreateQuizAsync(GetUserId(), cancellationToken);
            return Ok(result);
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPost("submit")]
    public async Task<ActionResult<MentorQuizSubmitResponseDto>> Submit(
        [FromBody] MentorQuizSubmitRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mentorQuizService.SubmitAsync(GetUserId(), request, cancellationToken);
            return Ok(result);
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpDelete("registration")]
    public async Task<IActionResult> DeleteRegistration(CancellationToken cancellationToken)
    {
        try
        {
            await _mentorQuizService.DeleteFailedRegistrationAsync(GetUserId(), cancellationToken);
            return NoContent();
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    private int GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(value, out var userId))
        {
            throw new UnauthorizedAccessException();
        }

        return userId;
    }
}
