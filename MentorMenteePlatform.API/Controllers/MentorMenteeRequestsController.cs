using System.Security.Claims;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor/mentee-requests")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMentorName)]
public class MentorMenteeRequestsController : ControllerBase
{
    private readonly IMentorDashboardService _dashboardService;

    public MentorMenteeRequestsController(IMentorDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpPost("{id:int}/accept")]
    public async Task<IActionResult> Accept(int id)
    {
        try
        {
            await _dashboardService.AcceptMenteeRequestAsync(GetUserId(), id);
            return NoContent();
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id)
    {
        try
        {
            await _dashboardService.RejectMenteeRequestAsync(GetUserId(), id);
            return NoContent();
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
