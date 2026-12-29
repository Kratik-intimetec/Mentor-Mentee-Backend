using System.Collections.Concurrent;
using System.Text.Json;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MentorMenteePlatform.Infrastructure.Services;

public sealed class PendingCertificateStore : IPendingCertificateStore
{
    private static readonly JsonSerializerOptions MetaJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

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
        LoadPersistedPendingUploads();
    }

    public async Task<PendingCertificateUpload> SavePendingAsync(
        Stream content,
        string originalFileName,
        string contentType,
        string skillName,
        string? clientIp = null,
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
            CreatedAtUtc = DateTime.UtcNow,
            ClientIp = clientIp?.Trim() ?? string.Empty
        };

        _uploads[id] = pending;
        PersistMeta(pending);
        return pending;
    }

    public PendingCertificateUpload? Get(Guid uploadId)
    {
        CleanupExpiredUploads();
        if (_uploads.TryGetValue(uploadId, out var pending))
        {
            return pending;
        }

        var loaded = TryLoadMeta(uploadId);
        if (loaded is not null)
        {
            _uploads[uploadId] = loaded;
        }

        return loaded;
    }

    public void MarkVerified(Guid uploadId)
    {
        if (_uploads.TryGetValue(uploadId, out var pending))
        {
            pending.IsVerified = true;
            PersistMeta(pending);
        }
    }

    public void MarkConsumed(Guid uploadId)
    {
        if (_uploads.TryGetValue(uploadId, out var pending))
        {
            pending.IsConsumed = true;
            PersistMeta(pending);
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
        DeleteMeta(uploadId);
        pending.TempFilePath = permanentPath;
        return permanentPath;
    }

    public void Delete(Guid uploadId)
    {
        if (!_uploads.TryRemove(uploadId, out var pending))
        {
            pending = TryLoadMeta(uploadId);
            if (pending is null)
            {
                return;
            }
        }

        TryDeleteFile(pending.TempFilePath);
        DeleteMeta(uploadId);
    }

    public int CountActivePendingForIp(string? clientIp)
    {
        if (string.IsNullOrWhiteSpace(clientIp))
        {
            return 0;
        }

        CleanupExpiredUploads();
        var key = clientIp.Trim();
        return _uploads.Count(pair =>
            !pair.Value.IsConsumed
            && string.Equals(pair.Value.ClientIp, key, StringComparison.OrdinalIgnoreCase));
    }

    public bool FileExists(string path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path);

    public void TryDeleteFile(string path)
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
            // Best-effort cleanup for certificate files.
        }
    }

    public Stream OpenRead(string path) => File.OpenRead(path);

    private void LoadPersistedPendingUploads()
    {
        foreach (var metaPath in Directory.EnumerateFiles(_pendingRoot, "*.meta.json"))
        {
            try
            {
                var json = File.ReadAllText(metaPath);
                var pending = JsonSerializer.Deserialize<PendingCertificateUpload>(json, MetaJsonOptions);
                if (pending is null || pending.Id == Guid.Empty)
                {
                    continue;
                }

                if (!File.Exists(pending.TempFilePath))
                {
                    TryDeleteFile(metaPath);
                    continue;
                }

                _uploads[pending.Id] = pending;
            }
            catch
            {
                // Skip corrupt metadata; cleanup will remove orphans later.
            }
        }

        CleanupExpiredUploads();
    }

    private void PersistMeta(PendingCertificateUpload pending)
    {
        var metaPath = GetMetaPath(pending.Id);
        var json = JsonSerializer.Serialize(pending, MetaJsonOptions);
        File.WriteAllText(metaPath, json);
    }

    private void DeleteMeta(Guid uploadId) => TryDeleteFile(GetMetaPath(uploadId));

    private string GetMetaPath(Guid uploadId) =>
        Path.Combine(_pendingRoot, $"{uploadId:N}.meta.json");

    private PendingCertificateUpload? TryLoadMeta(Guid uploadId)
    {
        var metaPath = GetMetaPath(uploadId);
        if (!File.Exists(metaPath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(metaPath);
            var pending = JsonSerializer.Deserialize<PendingCertificateUpload>(json, MetaJsonOptions);
            if (pending is null || !File.Exists(pending.TempFilePath))
            {
                TryDeleteFile(metaPath);
                return null;
            }

            return pending;
        }
        catch
        {
            return null;
        }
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

        foreach (var filePath in Directory.EnumerateFiles(_pendingRoot))
        {
            var name = Path.GetFileName(filePath);
            if (name.EndsWith(".meta.json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out var id))
            {
                continue;
            }

            if (_uploads.ContainsKey(id))
            {
                continue;
            }

            var created = File.GetCreationTimeUtc(filePath);
            if (now - created <= expiry)
            {
                var loaded = TryLoadMeta(id);
                if (loaded is not null)
                {
                    _uploads[id] = loaded;
                }

                continue;
            }

            TryDeleteFile(filePath);
            DeleteMeta(id);
        }
    }

    private static string ResolvePath(string contentRoot, string configuredPath) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(Path.Combine(contentRoot, configuredPath));
}
