using System.Text.Json;
using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.Extensions.Options;

namespace MentorMenteePlatform.Application.Services;

public class MentorQuizService : IMentorQuizService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IUserRepository _userRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly IQuizGenerator _quizGenerator;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IPendingCertificateStore _fileStore;
    private readonly IAppStrings _appStrings;
    private readonly QuizOptions _options;

    public MentorQuizService(
        IUserRepository userRepository,
        IQuizRepository quizRepository,
        IQuizGenerator quizGenerator,
        IJwtTokenGenerator jwtTokenGenerator,
        IPendingCertificateStore fileStore,
        IAppStrings appStrings,
        IOptions<QuizOptions> options)
    {
        _userRepository = userRepository;
        _quizRepository = quizRepository;
        _quizGenerator = quizGenerator;
        _jwtTokenGenerator = jwtTokenGenerator;
        _fileStore = fileStore;
        _appStrings = appStrings;
        _options = options.Value;
    }

    public async Task<MentorQuizResponseDto> GetOrCreateQuizAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var user = await RequirePendingQuizUserAsync(userId);

        var existing = await _quizRepository.GetOpenAttemptWithQuestionsAsync(userId);
        if (existing is not null)
        {
            if (existing.Questions.Count == 0)
            {
                // Remove only this empty open attempt so a prior submitted attempt stays intact.
                await _quizRepository.DeleteAttemptAsync(existing);
            }
            else
            {
                return MapAttempt(existing);
            }
        }

        var skillSlots = QuizSkillSelector.SelectSkillsForQuiz(
            QuizSkillSelector.ParseSkillsCsv(user.Skills),
            _options.QuestionCount,
            _options.MaxSkillNameLength);

        if (skillSlots.Count == 0)
        {
            throw new AppValidationException(_appStrings.MentorSkillsRequired);
        }

        IReadOnlyList<GeneratedQuizQuestion> generated;
        try
        {
            generated = await GenerateWithRetryAsync(skillSlots, cancellationToken);
        }
        catch (Exception)
        {
            throw new AppValidationException(_appStrings.QuizCreateFailed);
        }

        if (!QuizQuestionValidator.IsValid(generated, _options.QuestionCount, _options.OptionsPerQuestion))
        {
            throw new AppValidationException(_appStrings.QuizCreateFailed);
        }

        var attempt = new QuizAttempt
        {
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        var questions = generated.Select(q => new QuizQuestion
        {
            SkillName = q.SkillName,
            QuestionText = q.QuestionText,
            Options = JsonSerializer.Serialize(q.Options, JsonOptions),
            CorrectOption = q.CorrectOption.Trim()
        }).ToList();

        var created = await _quizRepository.CreateAttemptAsync(attempt, questions);
        return MapAttempt(created);
    }

    public async Task<MentorQuizSubmitResponseDto> SubmitAsync(
        int userId,
        MentorQuizSubmitRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await RequirePendingQuizUserAsync(userId);
        var attempt = await _quizRepository.GetOpenAttemptWithQuestionsAsync(userId);

        if (attempt is null)
        {
            return await RecoverSubmittedPassAsync(user);
        }

        if (attempt.Questions.Count == 0)
        {
            throw new AppValidationException(_appStrings.QuizCreateFailed);
        }

        if (attempt.SubmittedAt is not null)
        {
            throw new AppValidationException(_appStrings.QuizAlreadySubmitted);
        }

        var answers = request.Answers ?? [];
        if (answers.Count != attempt.Questions.Count
            || answers.Select(a => a.QuestionId).Distinct().Count() != attempt.Questions.Count)
        {
            throw new AppValidationException(_appStrings.QuizIncomplete);
        }

        var answerMap = answers.ToDictionary(a => a.QuestionId);
        var correct = 0;
        foreach (var question in attempt.Questions)
        {
            if (!answerMap.TryGetValue(question.Id, out var answer)
                || string.IsNullOrWhiteSpace(answer.SelectedOption))
            {
                throw new AppValidationException(_appStrings.QuizIncomplete);
            }

            if (string.Equals(
                    answer.SelectedOption.Trim(),
                    question.CorrectOption.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                correct++;
            }
        }

        var percentage = (int)Math.Round(100.0 * correct / attempt.Questions.Count, MidpointRounding.AwayFromZero);
        var passed = percentage > _options.PassMarkExclusivePercent;

        attempt.Score = percentage;
        attempt.SubmittedAt = DateTime.UtcNow;

        if (passed)
        {
            user.Status = UserStatus.Active;
            await _quizRepository.SaveAttemptAndUserAsync(attempt, user);
            return BuildPassResponse(user, percentage);
        }

        user.Status = UserStatus.Failed;
        await _quizRepository.SaveAttemptAndUserAsync(attempt, user);
        return new MentorQuizSubmitResponseDto
        {
            Percentage = percentage,
            Passed = false,
            Message = _appStrings.QuizFailMessage
        };
    }

    public async Task DeleteFailedRegistrationAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithCertificatesAsync(userId)
            ?? throw new AppValidationException(_appStrings.QuizNotFound);

        if (user.Status != UserStatus.Failed)
        {
            throw new AppValidationException(_appStrings.QuizDeleteNotAllowed);
        }

        var filePaths = user.MentorCertificates.Select(c => c.FilePath).ToList();

        try
        {
            await _quizRepository.DeleteAttemptsForUserAsync(userId);
            await _userRepository.DeleteUserGraphAsync(userId);
        }
        catch
        {
            throw new AppValidationException(_appStrings.QuizDeleteFailed);
        }

        foreach (var path in filePaths)
        {
            _fileStore.TryDeleteFile(path);
        }
    }

    private async Task<MentorQuizSubmitResponseDto> RecoverSubmittedPassAsync(User user)
    {
        var submitted = await _quizRepository.GetLatestSubmittedAttemptAsync(user.Id)
            ?? throw new AppValidationException(_appStrings.QuizNotFound);

        var score = submitted.Score ?? 0;
        if (score <= _options.PassMarkExclusivePercent)
        {
            throw new AppValidationException(_appStrings.QuizAlreadySubmitted);
        }

        if (user.Status == UserStatus.PendingQuiz)
        {
            user.Status = UserStatus.Active;
            await _userRepository.UpdateAsync(user);
        }

        return BuildPassResponse(user, score);
    }

    private MentorQuizSubmitResponseDto BuildPassResponse(User user, int percentage)
    {
        var roleName = user.UserRoles.FirstOrDefault()?.Role.Name ?? _appStrings.RoleMentor;
        return new MentorQuizSubmitResponseDto
        {
            Percentage = percentage,
            Passed = true,
            Message = _appStrings.QuizPassMessage,
            Token = _jwtTokenGenerator.GenerateToken(user, roleName),
            TokenPurpose = TokenPurposes.Access
        };
    }

    private async Task<IReadOnlyList<GeneratedQuizQuestion>> GenerateWithRetryAsync(
        IReadOnlyList<string> skillSlots,
        CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        var attempts = 1 + Math.Max(0, _options.GeminiRetryCount);

        for (var i = 0; i < attempts; i++)
        {
            try
            {
                var generated = await _quizGenerator.GenerateAsync(skillSlots, cancellationToken);
                if (QuizQuestionValidator.IsValid(generated, _options.QuestionCount, _options.OptionsPerQuestion))
                {
                    return generated;
                }
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }

        if (lastError is not null)
        {
            throw lastError;
        }

        throw new InvalidOperationException("Generated quiz failed validation.");
    }

    private async Task<User> RequirePendingQuizUserAsync(int userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new AppValidationException(_appStrings.QuizNotFound);

        if (user.Status != UserStatus.PendingQuiz)
        {
            throw new AppValidationException(_appStrings.QuizRequiresPendingStatus);
        }

        return user;
    }

    private static MentorQuizResponseDto MapAttempt(QuizAttempt attempt) =>
        new()
        {
            AttemptId = attempt.Id,
            Questions = attempt.Questions
                .OrderBy(q => q.Id)
                .Select(q => new QuizQuestionDto
                {
                    Id = q.Id,
                    SkillName = q.SkillName,
                    QuestionText = q.QuestionText,
                    Options = DeserializeOptions(q.Options)
                })
                .ToList()
        };

    private static IReadOnlyList<string> DeserializeOptions(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
