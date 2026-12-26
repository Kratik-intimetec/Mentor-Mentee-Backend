using System.Security.Claims;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor/profile")]
[Authorize(Policy = "AccessOnly", Roles = AppStrings.RoleMentorName)]
public class MentorProfileController : ControllerBase
{
    private readonly IMentorProfileService _profileService;

    public MentorProfileController(IMentorProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    public async Task<ActionResult<MentorProfileDto>> GetProfile()
    {
        try
        {
            return Ok(await _profileService.GetProfileAsync(GetUserId()));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPut("skills")]
    public async Task<ActionResult<MentorProfileDto>> UpdateSkills(
        [FromBody] UpdateMentorSkillsRequestDto request)
    {
        try
        {
            return Ok(await _profileService.UpdateSkillsAsync(GetUserId(), request));
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpGet("certificates/{id:int}")]
    public async Task<IActionResult> GetCertificate(int id)
    {
        try
        {
            var result = await _profileService.GetCertificateAsync(GetUserId(), id);
            if (result is null)
            {
                return NotFound(new LoginErrorResponseDto
                {
                    Message = AppStrings.MentorCertificateNotFoundMessage
                });
            }

            var (content, contentType, fileName) = result.Value;
            return File(content, contentType, fileName);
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
