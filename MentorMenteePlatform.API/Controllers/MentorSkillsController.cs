using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor-skills")]
public class MentorSkillsController : ControllerBase
{
    private readonly IMentorSkillService _mentorSkillService;

    public MentorSkillsController(IMentorSkillService mentorSkillService)
    {
        _mentorSkillService = mentorSkillService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SkillDto>>> GetSkills()
    {
        var skills = await _mentorSkillService.GetSkillsAsync();
        return Ok(skills);
    }
}
