using MentorMenteePlatform.API.Controllers;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace MentorMenteePlatform.Test.Auth;

[TestFixture]
public class SkillServiceTests
{
    [Test]
    public async Task GetSkillsAsync_ReturnsMappedDtos()
    {
        var repo = new Mock<IMenteeSkillRepository>();
        repo.Setup(x => x.GetAllAsync()).ReturnsAsync(
        [
            new MenteeSkill { Id = 1, Name = "Python" },
            new MenteeSkill { Id = 2, Name = "Java" }
        ]);

        var skills = await new SkillService(repo.Object).GetSkillsAsync();

        Assert.That(skills, Has.Count.EqualTo(2));
        Assert.That(skills[0].Name, Is.EqualTo("Python"));
    }

    [Test]
    public async Task SkillsController_GetSkills_ReturnsOk()
    {
        var skillService = new Mock<ISkillService>();
        skillService.Setup(x => x.GetSkillsAsync()).ReturnsAsync(
        [
            new SkillDto { Id = 1, Name = "Python" }
        ]);

        var controller = new SkillsController(skillService.Object);
        var result = await controller.GetSkills();

        Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
    }
}
