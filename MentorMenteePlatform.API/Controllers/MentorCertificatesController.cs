using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/mentor-certificates")]
public class MentorCertificatesController : ControllerBase
{
    private readonly IMentorCertificateService _mentorCertificateService;
    private readonly IAppStrings _appStrings;

    public MentorCertificatesController(
        IMentorCertificateService mentorCertificateService,
        IAppStrings appStrings)
    {
        _mentorCertificateService = mentorCertificateService;
        _appStrings = appStrings;
    }

    [HttpPost("verify")]
    [AllowAnonymous]
    [EnableRateLimiting("certificate-verify")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<CertificateVerifyResponseDto>> Verify(
        IFormFile file,
        [FromForm] string skillName,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length <= 0)
        {
            return BadRequest(new LoginErrorResponseDto { Message = _appStrings.InvalidCertificateFile });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = await _mentorCertificateService.VerifyUploadAsync(
                stream,
                file.FileName,
                file.Length,
                skillName,
                clientIp,
                cancellationToken);
            return Ok(result);
        }
        catch (AppValidationException ex)
        {
            return BadRequest(new LoginErrorResponseDto { Message = ex.Message });
        }
    }
}
