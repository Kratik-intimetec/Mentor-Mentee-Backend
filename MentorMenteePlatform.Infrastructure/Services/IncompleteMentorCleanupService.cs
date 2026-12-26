using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MentorMenteePlatform.Infrastructure.Services;

public sealed class IncompleteMentorCleanupService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly QuizOptions _options;
    private readonly ILogger<IncompleteMentorCleanupService> _logger;

    public IncompleteMentorCleanupService(
        IServiceScopeFactory scopeFactory,
        IOptions<QuizOptions> options,
        ILogger<IncompleteMentorCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Incomplete mentor cleanup failed.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task CleanupAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var quizzes = scope.ServiceProvider.GetRequiredService<IQuizRepository>();

        var cutoff = DateTime.UtcNow.AddHours(-Math.Max(1, _options.IncompleteRegistrationExpiryHours));
        var expired = await users.GetExpiredIncompleteMentorsAsync(cutoff, cancellationToken);

        foreach (var user in expired)
        {
            if (user.Status is not (UserStatus.PendingQuiz or UserStatus.Failed))
            {
                continue;
            }

            var filePaths = user.MentorCertificates.Select(c => c.FilePath).ToList();
            try
            {
                await quizzes.DeleteAttemptsForUserAsync(user.Id);
                await users.DeleteUserGraphAsync(user.Id);
                foreach (var path in filePaths)
                {
                    TryDeleteFile(path);
                }

                _logger.LogInformation("Deleted expired incomplete mentor user {UserId}.", user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete expired mentor user {UserId}.", user.Id);
            }
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort.
        }
    }
}
