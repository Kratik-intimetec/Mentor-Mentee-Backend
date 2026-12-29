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
[Route("api/mentor/mentees")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMentorName)]
public class MentorMenteesController : ControllerBase
{
    private readonly IMentorDashboardService _dashboardService;

    public MentorMenteesController(IMentorDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MentorMenteeDto>>> GetMentees()
    {
        try
        {
            return Ok(await _dashboardService.GetMenteesAsync(User.GetRequiredUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }
}
