using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Moq;

namespace MentorMenteePlatform.Test.Mentor;

[TestFixture]
public class MentorProfileServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _users = null!;
    private Mock<IPendingCertificateStore> _pending = null!;
    private MentorProfileService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _pending = new Mock<IPendingCertificateStore>();
        _service = new MentorProfileService(_users.Object, _pending.Object, _appStrings);
    }

    [Test]
    public async Task GetProfileAsync_OmitsPasswordAndPaths()
    {
        var mentor = Mentor(5, "Python");
        mentor.PasswordHash = "secret";
        mentor.MentorCertificates.Add(new MentorCertificate
        {
            Id = 1,
            SkillName = "Python",
            FileName = "python.pdf",
            FilePath = "C:/secret/path.pdf",
            ContentType = "application/pdf"
        });
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(mentor);

        var profile = await _service.GetProfileAsync(5);

        Assert.That(profile.Email, Is.EqualTo("sarah@example.com"));
        Assert.That(profile.ContactNumber, Is.EqualTo("9876543210"));
        Assert.That(profile.Certificates, Has.Count.EqualTo(1));
        Assert.That(profile.Certificates[0].FileName, Is.EqualTo("python.pdf"));
        Assert.That(profile.GetType().GetProperty("PasswordHash"), Is.Null);
        Assert.That(profile.Certificates[0].GetType().GetProperty("FilePath"), Is.Null);
    }

    [Test]
    public async Task GetProfileAsync_ExistingUserWithoutContactNumber_ReturnsNull()
    {
        var mentor = Mentor(5, "Python");
        mentor.ContactNumber = null;
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(mentor);

        var profile = await _service.GetProfileAsync(5);

        Assert.That(profile.ContactNumber, Is.Null);
    }

    [Test]
    public void UpdateSkillsAsync_EmptySkills_Throws()
    {
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(Mentor(5, "Python"));

        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.UpdateSkillsAsync(5, new UpdateMentorSkillsRequestDto { Skills = [] }));
    }

    [Test]
    public void UpdateSkillsAsync_DuplicateSkills_Throws()
    {
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(Mentor(5, "Python"));

        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.UpdateSkillsAsync(5, new UpdateMentorSkillsRequestDto
            {
                Skills = ["Python", "python"]
            }));
    }

    [Test]
    public void UpdateSkillsAsync_NewSkillWithoutCertificate_Throws()
    {
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(Mentor(5, "Python"));

        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.UpdateSkillsAsync(5, new UpdateMentorSkillsRequestDto
            {
                Skills = ["Python", "Java"],
                CertificateUploadIds = []
            }));
    }

    [Test]
    public async Task UpdateSkillsAsync_RemoveLastSkillBlocked_ByEmptyList()
    {
        var mentor = Mentor(5, "Python");
        mentor.MentorCertificates.Add(Cert(1, "Python"));
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(mentor);

        Assert.ThrowsAsync<AppValidationException>(() =>
            _service.UpdateSkillsAsync(5, new UpdateMentorSkillsRequestDto { Skills = [] }));

        _users.Verify(
            x => x.UpdateMentorSkillsAsync(It.IsAny<User>(), It.IsAny<IReadOnlyList<MentorCertificate>>()),
            Times.Never);
        await Task.CompletedTask;
    }

    [Test]
    public async Task UpdateSkillsAsync_AddSkillWithValidUpload_Succeeds()
    {
        var mentor = Mentor(5, "Python");
        mentor.MentorCertificates.Add(Cert(1, "Python"));
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(mentor);

        var uploadId = Guid.NewGuid();
        _pending.Setup(x => x.Get(uploadId)).Returns(new PendingCertificateUpload
        {
            Id = uploadId,
            SkillName = "Java",
            OriginalFileName = "java.pdf",
            ContentType = "application/pdf",
            IsVerified = true,
            IsConsumed = false,
            TempFilePath = "temp"
        });
        _pending.Setup(x => x.PromoteToPermanentAsync(uploadId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("permanent/java.pdf");

        var profile = await _service.UpdateSkillsAsync(5, new UpdateMentorSkillsRequestDto
        {
            Skills = ["Python", "Java"],
            CertificateUploadIds = [uploadId]
        });

        Assert.That(profile.Skills, Does.Contain("Java"));
        _users.Verify(
            x => x.UpdateMentorSkillsAsync(mentor, It.Is<IReadOnlyList<MentorCertificate>>(c => c.Count == 0)),
            Times.Once);
        _pending.Verify(x => x.MarkConsumed(uploadId), Times.Once);
    }

    [Test]
    public async Task UpdateSkillsAsync_RollbackDeletesPromotedFileOnFailure()
    {
        var mentor = Mentor(5, "Python");
        mentor.MentorCertificates.Add(Cert(1, "Python"));
        _users.Setup(x => x.GetByIdWithCertificatesAsync(5)).ReturnsAsync(mentor);

        var uploadId = Guid.NewGuid();
        var permanent = Path.Combine(Path.GetTempPath(), $"mentor-cert-{Guid.NewGuid():N}.pdf");
        await File.WriteAllTextAsync(permanent, "pdf");
        _pending.Setup(x => x.Get(uploadId)).Returns(new PendingCertificateUpload
        {
            Id = uploadId,
            SkillName = "Java",
            OriginalFileName = "java.pdf",
            ContentType = "application/pdf",
            IsVerified = true,
            IsConsumed = false,
            TempFilePath = "temp"
        });
        _pending.Setup(x => x.PromoteToPermanentAsync(uploadId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(permanent);
        _pending.Setup(x => x.TryDeleteFile(permanent)).Callback<string>(p =>
        {
            if (File.Exists(p))
            {
                File.Delete(p);
            }
        });
        _users.Setup(x => x.UpdateMentorSkillsAsync(It.IsAny<User>(), It.IsAny<IReadOnlyList<MentorCertificate>>()))
            .ThrowsAsync(new InvalidOperationException("db fail"));

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateSkillsAsync(5, new UpdateMentorSkillsRequestDto
            {
                Skills = ["Python", "Java"],
                CertificateUploadIds = [uploadId]
            }));

        Assert.That(File.Exists(permanent), Is.False);
    }

    private static User Mentor(int id, string skills) => new()
    {
        Id = id,
        FirstName = "Sarah",
        LastName = "Miller",
        Email = "sarah@example.com",
        ContactNumber = "9876543210",
        Skills = skills,
        YearsOfExperience = 8,
        Status = UserStatus.Active,
        UserRoles = [new UserRole { Role = new Role { Name = AppStrings.RoleMentorName } }]
    };

    private static MentorCertificate Cert(int id, string skill) => new()
    {
        Id = id,
        SkillName = skill,
        FileName = $"{skill}.pdf",
        FilePath = $"path/{skill}.pdf",
        ContentType = "application/pdf"
    };
}
