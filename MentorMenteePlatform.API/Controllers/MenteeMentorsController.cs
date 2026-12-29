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
[Route("api/mentee/mentors")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMenteeName)]
public class MenteeMentorsController : ControllerBase
{
    private readonly IMenteeMentorshipService _mentorshipService;

    public MenteeMentorsController(IMenteeMentorshipService mentorshipService)
    {
        _mentorshipService = mentorshipService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MentorDirectoryItemDto>>> GetMentors()
    {
        try
        {
            return Ok(await _mentorshipService.GetMentorsAsync(User.GetRequiredUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }
}
