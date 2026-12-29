using System.Security.Claims;
using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace MentorMenteePlatform.Test.Mentor;

[TestFixture]
public class MentorControllerTests
{
    [Test]
    public async Task DashboardSummary_UsesTokenUserIdAndOffset()
    {
        var service = new Mock<IMentorDashboardService>();
        service.Setup(x => x.GetSummaryAsync(42, 330))
            .ReturnsAsync(new MentorDashboardSummaryDto { Name = "Sarah", Role = "Mentor" });

        var controller = new MentorDashboardController(service.Object)
        {
            ControllerContext = CreateContext(42, "Mentor")
        };

        var result = await controller.GetSummary(330);

        Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        service.Verify(x => x.GetSummaryAsync(42, 330), Times.Once);
    }

    [Test]
    public async Task Mentees_UsesTokenUserId()
    {
        var service = new Mock<IMentorDashboardService>();
        service.Setup(x => x.GetMenteesAsync(42))
            .ReturnsAsync(
            [
                new MentorMenteeDto { MenteeUserId = 20, Name = "Yash Gupta", Skills = ["Python"] }
            ]);

        var controller = new MentorMenteesController(service.Object)
        {
            ControllerContext = CreateContext(42, "Mentor")
        };

        var result = await controller.GetMentees();

        Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        service.Verify(x => x.GetMenteesAsync(42), Times.Once);
    }

    [Test]
    public async Task AcceptRequest_UsesTokenUserId()
    {
        var service = new Mock<IMentorDashboardService>();
        var controller = new MentorMenteeRequestsController(service.Object)
        {
            ControllerContext = CreateContext(42, "Mentor")
        };

        var result = await controller.Accept(9);

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        service.Verify(x => x.AcceptMenteeRequestAsync(42, 9), Times.Once);
    }

    [Test]
    public async Task RejectRequest_UsesTokenUserId()
    {
        var service = new Mock<IMentorDashboardService>();
        var controller = new MentorMenteeRequestsController(service.Object)
        {
            ControllerContext = CreateContext(42, "Mentor")
        };

        var result = await controller.Reject(9);

        Assert.That(result, Is.InstanceOf<NoContentResult>());
        service.Verify(x => x.RejectMenteeRequestAsync(42, 9), Times.Once);
    }

    [Test]
    public async Task ProfileGet_UsesTokenUserId()
    {
        var service = new Mock<IMentorProfileService>();
        service.Setup(x => x.GetProfileAsync(42))
            .ReturnsAsync(new MentorProfileDto { UserId = 42, Name = "Sarah", Email = "a@b.com" });

        var controller = new MentorProfileController(service.Object)
        {
            ControllerContext = CreateContext(42, "Mentor")
        };

        var result = await controller.GetProfile();

        Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        service.Verify(x => x.GetProfileAsync(42), Times.Once);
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
