using System.Security.Claims;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentee/mentorship-requests")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMenteeName)]
public class MenteeMentorshipRequestsController : ControllerBase
{
    private readonly IMenteeMentorshipService _mentorshipService;

    public MenteeMentorshipRequestsController(IMenteeMentorshipService mentorshipService)
    {
        _mentorshipService = mentorshipService;
    }

    [HttpPost]
    public async Task<ActionResult<MentorshipRequestCreatedDto>> Create(
        [FromBody] CreateMentorshipRequestDto request)
    {
        try
        {
            return Ok(await _mentorshipService.CreateRequestAsync(GetUserId(), request));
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
