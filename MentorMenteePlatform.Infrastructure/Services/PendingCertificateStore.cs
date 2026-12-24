using System.Collections.Concurrent;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MentorMenteePlatform.Infrastructure.Services;

public sealed class PendingCertificateStore : IPendingCertificateStore
{
    private readonly ConcurrentDictionary<Guid, PendingCertificateUpload> _uploads = new();
    private readonly MentorOnboardingOptions _options;
    private readonly string _pendingRoot;
    private readonly string _permanentRoot;
    private readonly object _cleanupLock = new();
    private DateTime _lastCleanupUtc = DateTime.MinValue;

    public PendingCertificateStore(
        IOptions<MentorOnboardingOptions> options,
        IHostEnvironment hostEnvironment)
    {
        _options = options.Value;
        _pendingRoot = ResolvePath(hostEnvironment.ContentRootPath, _options.PendingStoragePath);
        _permanentRoot = ResolvePath(hostEnvironment.ContentRootPath, _options.CertificateStoragePath);
        Directory.CreateDirectory(_pendingRoot);
        Directory.CreateDirectory(_permanentRoot);
    }

    public async Task<PendingCertificateUpload> SavePendingAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string skillName,
        CancellationToken cancellationToken = default)
    {
        CleanupExpiredUploads();

        var id = Guid.NewGuid();
        var extension = contentType switch
        {
            "application/pdf" => ".pdf",
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            _ => Path.GetExtension(originalFileName)
        };

        var tempPath = Path.Combine(_pendingRoot, $"{id:N}{extension}");
        await using (var fileStream = File.Create(tempPath))
        {
            await content.CopyToAsync(fileStream, cancellationToken);
        }

        var pending = new PendingCertificateUpload
        {
            Id = id,
            SkillName = skillName,
            TempFilePath = tempPath,
            OriginalFileName = Path.GetFileName(originalFileName),
            ContentType = contentType,
            IsVerified = false,
            IsConsumed = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        _uploads[id] = pending;
        return pending;
    }

    public PendingCertificateUpload? Get(Guid uploadId)
    {
        CleanupExpiredUploads();
        return _uploads.TryGetValue(uploadId, out var pending) ? pending : null;
    }

    public void MarkVerified(Guid uploadId)
    {
        if (_uploads.TryGetValue(uploadId, out var pending))
        {
            pending.IsVerified = true;
        }
    }

    public void MarkConsumed(Guid uploadId)
    {
        if (_uploads.TryGetValue(uploadId, out var pending))
        {
            pending.IsConsumed = true;
        }
    }

    public async Task<string> PromoteToPermanentAsync(
        Guid uploadId,
        CancellationToken cancellationToken = default)
    {
        var pending = Get(uploadId)
            ?? throw new InvalidOperationException($"Pending upload {uploadId} was not found.");

        var extension = Path.GetExtension(pending.TempFilePath);
        var permanentPath = Path.Combine(_permanentRoot, $"{uploadId:N}{extension}");

        await using (var source = File.OpenRead(pending.TempFilePath))
        await using (var destination = File.Create(permanentPath))
        {
            await source.CopyToAsync(destination, cancellationToken);
        }

        TryDeleteFile(pending.TempFilePath);
        pending.TempFilePath = permanentPath;
        return permanentPath;
    }

    public void Delete(Guid uploadId)
    {
        if (!_uploads.TryRemove(uploadId, out var pending))
        {
            return;
        }

        TryDeleteFile(pending.TempFilePath);
    }

    private void CleanupExpiredUploads()
    {
        var now = DateTime.UtcNow;
        lock (_cleanupLock)
        {
            if ((now - _lastCleanupUtc).TotalMinutes < 5)
            {
                return;
            }

            _lastCleanupUtc = now;
        }

        var expiry = TimeSpan.FromMinutes(_options.PendingUploadRetentionMinutes);
        foreach (var pair in _uploads)
        {
            if (pair.Value.IsConsumed)
            {
                continue;
            }

            if (now - pair.Value.CreatedAtUtc <= expiry)
            {
                continue;
            }

            Delete(pair.Key);
        }
    }

    private static string ResolvePath(string contentRoot, string configuredPath) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(Path.Combine(contentRoot, configuredPath));

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort cleanup for temp certificate files.
        }
    }
}
