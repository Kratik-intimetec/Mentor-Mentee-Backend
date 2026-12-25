using System.Security.Claims;
using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace MentorMenteePlatform.Test.Mentee;

[TestFixture]
public class MenteeControllerTests
{
    [Test]
    public async Task DashboardSummary_UsesTokenUserId()
    {
        var service = new Mock<IMenteeDashboardService>();
        service.Setup(x => x.GetSummaryAsync(42)).ReturnsAsync(new MenteeDashboardSummaryDto
        {
            Name = "Yash",
            Role = "Mentee",
            UpcomingSessionCount = 0
        });

        var controller = new MenteeDashboardController(service.Object)
        {
            ControllerContext = CreateContext(42, "Mentee")
        };

        var result = await controller.GetSummary();

        Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        service.Verify(x => x.GetSummaryAsync(42), Times.Once);
        service.Verify(x => x.GetSummaryAsync(It.Is<int>(id => id != 42)), Times.Never);
    }

    [Test]
    public async Task ProfileUpdateSkills_UsesTokenUserId()
    {
        var service = new Mock<IMenteeProfileService>();
        service.Setup(x => x.UpdateSkillsAsync(42, It.IsAny<UpdateMenteeSkillsRequestDto>()))
            .ReturnsAsync(new MenteeProfileDto { UserId = 42, Name = "Yash", Email = "a@b.com", Role = "Mentee" });

        var controller = new MenteeProfileController(service.Object)
        {
            ControllerContext = CreateContext(42, "Mentee")
        };

        var result = await controller.UpdateSkills(new UpdateMenteeSkillsRequestDto { SkillIds = [1] });

        Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        service.Verify(x => x.UpdateSkillsAsync(42, It.IsAny<UpdateMenteeSkillsRequestDto>()), Times.Once);
    }

    private static ControllerContext CreateContext(int userId, string role)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ], "Test");

        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }
}
