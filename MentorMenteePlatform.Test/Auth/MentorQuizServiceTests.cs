using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Application.Services;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.Extensions.Options;
using Moq;

namespace MentorMenteePlatform.Test.Auth;

[TestFixture]
public class MentorQuizServiceTests
{
    private readonly IAppStrings _appStrings = new AppStrings();
    private Mock<IUserRepository> _users = null!;
    private Mock<IQuizRepository> _quizzes = null!;
    private Mock<IQuizGenerator> _generator = null!;
    private Mock<IJwtTokenGenerator> _jwt = null!;
    private Mock<IPendingCertificateStore> _files = null!;
    private MentorQuizService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _quizzes = new Mock<IQuizRepository>();
        _generator = new Mock<IQuizGenerator>();
        _jwt = new Mock<IJwtTokenGenerator>();
        _files = new Mock<IPendingCertificateStore>();
        _service = new MentorQuizService(
            _users.Object,
            _quizzes.Object,
            _generator.Object,
            _jwt.Object,
            _files.Object,
            _appStrings,
            Options.Create(new QuizOptions
            {
                QuestionCount = 10,
                OptionsPerQuestion = 4,
                PassMarkExclusivePercent = 85,
                GeminiRetryCount = 1
            }));
    }

    private static User PendingMentor(int id = 1) => new()
    {
        Id = id,
        Email = "mentor@example.com",
        FirstName = "Mentor",
        LastName = "Person",
        Skills = "Python, Java",
        Status = UserStatus.PendingQuiz,
        UserRoles =
        [
            new UserRole { Role = new Role { Name = AppStrings.RoleMentorName } }
        ]
    };

    private static List<QuizQuestion> BuildQuestions(int correctCountForScoringSetup = 10)
    {
        var questions = new List<QuizQuestion>();
        for (var i = 1; i <= 10; i++)
        {
            questions.Add(new QuizQuestion
            {
                Id = i,
                SkillName = "Python",
                QuestionText = $"Question {i}?",
                Options = "[\"A\",\"B\",\"C\",\"D\"]",
                CorrectOption = "A"
            });
        }

        return questions;
    }

    private static MentorQuizSubmitRequestDto AnswersSelecting(Func<int, string> selector)
    {
        var answers = new List<QuizAnswerDto>();
        for (var i = 1; i <= 10; i++)
        {
            answers.Add(new QuizAnswerDto { QuestionId = i, SelectedOption = selector(i) });
        }

        return new MentorQuizSubmitRequestDto { Answers = answers };
    }

    private void SetupPendingAttempt()
    {
        var user = PendingMentor();
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync(new QuizAttempt
        {
            Id = 5,
            UserId = 1,
            Questions = BuildQuestions()
        });
    }

    [TestCase(7, 70, false)]
    [TestCase(8, 80, false)]
    [TestCase(9, 90, true)]
    [TestCase(10, 100, true)]
    public async Task SubmitAsync_ScoreThresholds(int correctCount, int expectedPercent, bool passed)
    {
        SetupPendingAttempt();
        _quizzes.Setup(x => x.SaveAttemptAndUserAsync(It.IsAny<QuizAttempt>(), It.IsAny<User>()))
            .Returns(Task.CompletedTask);
        _jwt.Setup(x => x.GenerateToken(It.IsAny<User>(), It.IsAny<string>())).Returns("access-jwt");

        var request = AnswersSelecting(i => i <= correctCount ? "A" : "B");
        var result = await _service.SubmitAsync(1, request);

        Assert.That(result.Percentage, Is.EqualTo(expectedPercent));
        Assert.That(result.Passed, Is.EqualTo(passed));
        if (passed)
        {
            Assert.That(result.Token, Is.EqualTo("access-jwt"));
            Assert.That(result.TokenPurpose, Is.EqualTo(TokenPurposes.Access));
            _quizzes.Verify(
                x => x.SaveAttemptAndUserAsync(
                    It.IsAny<QuizAttempt>(),
                    It.Is<User>(u => u.Status == UserStatus.Active)),
                Times.Once);
            _users.Verify(x => x.DeleteUserGraphAsync(It.IsAny<int>()), Times.Never);
        }
        else
        {
            Assert.That(result.Token, Is.Null);
            _quizzes.Verify(
                x => x.SaveAttemptAndUserAsync(
                    It.IsAny<QuizAttempt>(),
                    It.Is<User>(u => u.Status == UserStatus.Failed)),
                Times.Once);
            _users.Verify(x => x.DeleteUserGraphAsync(It.IsAny<int>()), Times.Never);
        }
    }

    [Test]
    public async Task SubmitAsync_NoOpenAttempt_SubmittedPass_ActivatesAndReturnsAccessToken()
    {
        var user = PendingMentor();
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync((QuizAttempt?)null);
        _quizzes.Setup(x => x.GetLatestSubmittedAttemptAsync(1)).ReturnsAsync(new QuizAttempt
        {
            Id = 3,
            UserId = 1,
            Score = 90,
            SubmittedAt = DateTime.UtcNow.AddMinutes(-1),
            Questions = BuildQuestions()
        });
        _users.Setup(x => x.UpdateAsync(It.IsAny<User>())).Returns(Task.CompletedTask);
        _jwt.Setup(x => x.GenerateToken(It.IsAny<User>(), It.IsAny<string>())).Returns("access-jwt");

        var result = await _service.SubmitAsync(1, AnswersSelecting(_ => "A"));

        Assert.That(result.Passed, Is.True);
        Assert.That(result.Percentage, Is.EqualTo(90));
        Assert.That(result.Token, Is.EqualTo("access-jwt"));
        Assert.That(result.TokenPurpose, Is.EqualTo(TokenPurposes.Access));
        Assert.That(user.Status, Is.EqualTo(UserStatus.Active));
        _users.Verify(
            x => x.UpdateAsync(It.Is<User>(u => u.Id == 1 && u.Status == UserStatus.Active)),
            Times.Once);
    }

    [Test]
    public void SubmitAsync_IncompleteAnswers_Throws()
    {
        SetupPendingAttempt();
        var request = new MentorQuizSubmitRequestDto
        {
            Answers = [new QuizAnswerDto { QuestionId = 1, SelectedOption = "A" }]
        };

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.SubmitAsync(1, request));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizIncomplete));
    }

    [Test]
    public void SubmitAsync_RepeatedSubmission_Throws()
    {
        var user = PendingMentor();
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync(new QuizAttempt
        {
            Id = 5,
            UserId = 1,
            SubmittedAt = DateTime.UtcNow,
            Questions = BuildQuestions()
        });

        var ex = Assert.ThrowsAsync<AppValidationException>(
            () => _service.SubmitAsync(1, AnswersSelecting(_ => "A")));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizAlreadySubmitted));
    }

    [Test]
    public async Task GetOrCreateQuizAsync_ReturnsExistingWithoutCallingGemini()
    {
        var user = PendingMentor();
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync(new QuizAttempt
        {
            Id = 9,
            UserId = 1,
            Questions = BuildQuestions()
        });

        var result = await _service.GetOrCreateQuizAsync(1);

        Assert.That(result.AttemptId, Is.EqualTo(9));
        Assert.That(result.Questions.Count, Is.EqualTo(10));
        Assert.That(result.Questions[0].Options.Count, Is.EqualTo(4));
        _generator.Verify(
            x => x.GenerateAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetOrCreateQuizAsync_EmptyOpenAttempt_DeletesOnlyThatAttempt_ThenCreatesWithQuestions()
    {
        var user = PendingMentor();
        var emptyOpen = new QuizAttempt
        {
            Id = 7,
            UserId = 1,
            Questions = []
        };
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync(emptyOpen);
        _quizzes.Setup(x => x.DeleteAttemptAsync(emptyOpen)).Returns(Task.CompletedTask);

        var generated = Enumerable.Range(1, 10)
            .Select(i => new GeneratedQuizQuestion
            {
                SkillName = "Python",
                QuestionText = $"Question {i}?",
                Options = ["A", "B", "C", "D"],
                CorrectOption = "A"
            })
            .ToList();
        _generator
            .Setup(x => x.GenerateAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(generated);
        _quizzes
            .Setup(x => x.CreateAttemptAsync(
                It.IsAny<QuizAttempt>(),
                It.IsAny<IReadOnlyList<QuizQuestion>>()))
            .ReturnsAsync((QuizAttempt attempt, IReadOnlyList<QuizQuestion> questions) =>
            {
                attempt.Id = 99;
                foreach (var question in questions)
                {
                    attempt.Questions.Add(question);
                }

                return attempt;
            });

        var result = await _service.GetOrCreateQuizAsync(1);

        _quizzes.Verify(x => x.DeleteAttemptAsync(emptyOpen), Times.Once);
        _quizzes.Verify(x => x.DeleteAttemptsForUserAsync(It.IsAny<int>()), Times.Never);
        _quizzes.Verify(
            x => x.CreateAttemptAsync(
                It.IsAny<QuizAttempt>(),
                It.Is<IReadOnlyList<QuizQuestion>>(q => q.Count == 10)),
            Times.Once);
        Assert.That(result.AttemptId, Is.EqualTo(99));
        Assert.That(result.Questions.Count, Is.EqualTo(10));
        Assert.That(result.Questions.All(q => !string.IsNullOrWhiteSpace(q.QuestionText)), Is.True);
    }

    [Test]
    public void GetOrCreateQuizAsync_WhenUserNotPendingQuiz_ThrowsQuizRequiresPendingStatus()
    {
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(new User
        {
            Id = 1,
            Status = UserStatus.Active,
            Skills = "Python"
        });

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.GetOrCreateQuizAsync(1));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizRequiresPendingStatus));
    }

    [Test]
    public void GetOrCreateQuizAsync_InvalidGemini_ThrowsCreateFailedAndDeletesNothing()
    {
        var user = PendingMentor();
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync((QuizAttempt?)null);
        _generator
            .Setup(x => x.GenerateAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new GeneratedQuizQuestion { QuestionText = "bad" }]);

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.GetOrCreateQuizAsync(1));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizCreateFailed));
        _users.Verify(x => x.DeleteUserGraphAsync(It.IsAny<int>()), Times.Never);
    }

    [Test]
    public void GetOrCreateQuizAsync_GeminiFailure_ThrowsCreateFailed()
    {
        var user = PendingMentor();
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync((QuizAttempt?)null);
        _generator
            .Setup(x => x.GenerateAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gemini down"));

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.GetOrCreateQuizAsync(1));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizCreateFailed));
    }

    [Test]
    public async Task GetOrCreateQuizAsync_ResponseOmitsCorrectAnswers()
    {
        var user = PendingMentor();
        _users.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(user);
        _quizzes.Setup(x => x.GetOpenAttemptWithQuestionsAsync(1)).ReturnsAsync(new QuizAttempt
        {
            Id = 1,
            UserId = 1,
            Questions = BuildQuestions()
        });

        var result = await _service.GetOrCreateQuizAsync(1);
        var json = System.Text.Json.JsonSerializer.Serialize(result);
        Assert.That(json.Contains("correctOption", StringComparison.OrdinalIgnoreCase), Is.False);
        Assert.That(result.Questions[0].Options, Does.Contain("A"));
    }

    [Test]
    public async Task DeleteFailedRegistrationAsync_DeletesUserAndFiles()
    {
        var path = Path.Combine(Path.GetTempPath(), $"quiz-cert-{Guid.NewGuid():N}.pdf");
        await File.WriteAllTextAsync(path, "cert");
        _users.Setup(x => x.GetByIdWithCertificatesAsync(1)).ReturnsAsync(new User
        {
            Id = 1,
            Status = UserStatus.Failed,
            MentorCertificates = [new MentorCertificate { FilePath = path }]
        });
        _files.Setup(x => x.TryDeleteFile(path)).Callback<string>(p =>
        {
            if (File.Exists(p))
            {
                File.Delete(p);
            }
        });

        await _service.DeleteFailedRegistrationAsync(1);

        _quizzes.Verify(x => x.DeleteAttemptsForUserAsync(1), Times.Once);
        _users.Verify(x => x.DeleteUserGraphAsync(1), Times.Once);
        _files.Verify(x => x.TryDeleteFile(path), Times.Once);
        Assert.That(File.Exists(path), Is.False);
    }

    [Test]
    public void DeleteFailedRegistrationAsync_ActiveUser_Refused()
    {
        _users.Setup(x => x.GetByIdWithCertificatesAsync(1)).ReturnsAsync(new User
        {
            Id = 1,
            Status = UserStatus.Active
        });

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.DeleteFailedRegistrationAsync(1));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizDeleteNotAllowed));
        _users.Verify(x => x.DeleteUserGraphAsync(It.IsAny<int>()), Times.Never);
    }

    [Test]
    public void DeleteFailedRegistrationAsync_PendingQuiz_Refused()
    {
        _users.Setup(x => x.GetByIdWithCertificatesAsync(1)).ReturnsAsync(new User
        {
            Id = 1,
            Status = UserStatus.PendingQuiz
        });

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.DeleteFailedRegistrationAsync(1));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizDeleteNotAllowed));
    }

    [Test]
    public void DeleteFailedRegistrationAsync_DbFailure_ThrowsDeleteFailed()
    {
        _users.Setup(x => x.GetByIdWithCertificatesAsync(1)).ReturnsAsync(new User
        {
            Id = 1,
            Status = UserStatus.Failed,
            MentorCertificates = []
        });
        _quizzes.Setup(x => x.DeleteAttemptsForUserAsync(1)).ThrowsAsync(new InvalidOperationException("db"));

        var ex = Assert.ThrowsAsync<AppValidationException>(() => _service.DeleteFailedRegistrationAsync(1));
        Assert.That(ex!.Message, Is.EqualTo(_appStrings.QuizDeleteFailed));
    }
}
