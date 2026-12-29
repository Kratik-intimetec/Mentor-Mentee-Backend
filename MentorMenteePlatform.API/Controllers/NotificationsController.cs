using System.Security.Claims;
using MentorMenteePlatform.API.Extensions;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MentorMenteePlatform.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Policy = "AccessOnly")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> Get()
    {
        return Ok(await _notificationService.GetForUserAsync(User.GetRequiredUserId()));
    }

    [HttpPost("mark-read")]
    public async Task<IActionResult> MarkRead()
    {
        await _notificationService.MarkAllReadAsync(User.GetRequiredUserId());
        return NoContent();
    }
}
