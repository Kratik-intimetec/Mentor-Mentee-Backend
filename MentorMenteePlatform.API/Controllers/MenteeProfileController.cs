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
[Route("api/mentee/profile")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMenteeName)]
public class MenteeProfileController : ControllerBase
{
    private readonly IMenteeProfileService _profileService;

    public MenteeProfileController(IMenteeProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    public async Task<ActionResult<MenteeProfileDto>> GetProfile()
    {
        try
        {
            return Ok(await _profileService.GetProfileAsync(User.GetRequiredUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPut("skills")]
    public async Task<ActionResult<MenteeProfileDto>> UpdateSkills(
        [FromBody] UpdateMenteeSkillsRequestDto request)
    {
        try
        {
            return Ok(await _profileService.UpdateSkillsAsync(User.GetRequiredUserId(), request));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }
}
