using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Services;

public class MentorProfileService : IMentorProfileService
{
    private readonly IUserRepository _userRepository;
    private readonly IPendingCertificateStore _pendingCertificateStore;
    private readonly IAppStrings _appStrings;

    public MentorProfileService(
        IUserRepository userRepository,
        IPendingCertificateStore pendingCertificateStore,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _pendingCertificateStore = pendingCertificateStore;
        _appStrings = appStrings;
    }

    public async Task<MentorProfileDto> GetProfileAsync(int mentorUserId)
    {
        var mentor = await RequireMentorWithCertificatesAsync(mentorUserId);
        return MapProfile(mentor);
    }

    public async Task<MentorProfileDto> UpdateSkillsAsync(
        int mentorUserId,
        UpdateMentorSkillsRequestDto request)
    {
        var mentor = await RequireMentorWithCertificatesAsync(mentorUserId);
        var desiredSkills = NormalizeSkills(request.Skills);
        var existingByKey = mentor.MentorCertificates
            .GroupBy(c => SkillNameNormalizer.NormalizationKey(c.SkillName))
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var desiredKeys = desiredSkills
            .Select(SkillNameNormalizer.NormalizationKey)
            .ToHashSet(StringComparer.Ordinal);

        var toRemove = mentor.MentorCertificates
            .Where(c => !desiredKeys.Contains(SkillNameNormalizer.NormalizationKey(c.SkillName)))
            .ToList();

        var newSkillNames = desiredSkills
            .Where(skill => !existingByKey.ContainsKey(SkillNameNormalizer.NormalizationKey(skill)))
            .ToList();

        var pendingUploads = ResolveNewSkillUploads(newSkillNames, request.CertificateUploadIds);
        var promoted = new List<MentorCertificate>();

        try
        {
            foreach (var upload in pendingUploads)
            {
                var permanentPath = await _pendingCertificateStore.PromoteToPermanentAsync(upload.Id);
                promoted.Add(new MentorCertificate
                {
                    UserId = mentor.Id,
                    SkillName = upload.SkillName,
                    FileName = upload.OriginalFileName,
                    FilePath = permanentPath,
                    ContentType = upload.ContentType,
                    UploadedAt = DateTime.UtcNow
                });
                _pendingCertificateStore.MarkConsumed(upload.Id);
            }

            foreach (var certificate in toRemove)
            {
                mentor.MentorCertificates.Remove(certificate);
            }

            foreach (var certificate in promoted)
            {
                mentor.MentorCertificates.Add(certificate);
            }

            mentor.Skills = string.Join(", ", desiredSkills);
            await _userRepository.UpdateMentorSkillsAsync(mentor, toRemove);

            foreach (var certificate in toRemove)
            {
                TryDeleteFile(certificate.FilePath);
            }

            return MapProfile(mentor);
        }
        catch
        {
            foreach (var certificate in promoted)
            {
                TryDeleteFile(certificate.FilePath);
            }

            throw;
        }
    }

    public async Task<(Stream Content, string ContentType, string FileName)?> GetCertificateAsync(
        int mentorUserId,
        int certificateId)
    {
        var mentor = await RequireMentorWithCertificatesAsync(mentorUserId);
        var certificate = mentor.MentorCertificates.FirstOrDefault(c => c.Id == certificateId);
        if (certificate is null || !File.Exists(certificate.FilePath))
        {
            return null;
        }

        Stream content = File.OpenRead(certificate.FilePath);
        return (content, certificate.ContentType, certificate.FileName);
    }

    private List<string> NormalizeSkills(IReadOnlyList<string> skills)
    {
        if (skills.Count == 0)
        {
            throw new AppValidationException(_appStrings.MentorSkillsRequired);
        }

        var normalized = new List<string>();
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var skill in skills)
        {
            var name = SkillNameNormalizer.Normalize(skill);
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var key = SkillNameNormalizer.NormalizationKey(name);
            if (!keys.Add(key))
            {
                throw new AppValidationException(_appStrings.DuplicateMentorSkills);
            }

            normalized.Add(name);
        }

        if (normalized.Count == 0)
        {
            throw new AppValidationException(_appStrings.MentorSkillsRequired);
        }

        return normalized;
    }

    private IReadOnlyList<PendingCertificateUpload> ResolveNewSkillUploads(
        IReadOnlyList<string> newSkillNames,
        IReadOnlyList<Guid> uploadIds)
    {
        if (newSkillNames.Count == 0)
        {
            if (uploadIds.Count > 0)
            {
                throw new AppValidationException(_appStrings.InvalidCertificateUpload);
            }

            return [];
        }

        if (uploadIds.Count != newSkillNames.Count)
        {
            throw new AppValidationException(_appStrings.MentorNewSkillCertificateRequired);
        }

        if (uploadIds.Distinct().Count() != uploadIds.Count)
        {
            throw new AppValidationException(_appStrings.InvalidCertificateUpload);
        }

        var uploads = new List<PendingCertificateUpload>();
        var remainingSkills = newSkillNames
            .Select(SkillNameNormalizer.NormalizationKey)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var uploadId in uploadIds)
        {
            var pending = _pendingCertificateStore.Get(uploadId)
                ?? throw new AppValidationException(_appStrings.InvalidCertificateUpload);

            if (pending.IsConsumed)
            {
                throw new AppValidationException(_appStrings.CertificateAlreadyUsed);
            }

            if (!pending.IsVerified)
            {
                throw new AppValidationException(_appStrings.CertificateNotVerified);
            }

            var skillKey = SkillNameNormalizer.NormalizationKey(pending.SkillName);
            if (!remainingSkills.Remove(skillKey))
            {
                throw new AppValidationException(_appStrings.CertificateSkillMismatch);
            }

            uploads.Add(pending);
        }

        if (remainingSkills.Count > 0)
        {
            throw new AppValidationException(_appStrings.MentorNewSkillCertificateRequired);
        }

        return uploads;
    }

    private async Task<User> RequireMentorWithCertificatesAsync(int mentorUserId)
    {
        var user = await _userRepository.GetByIdWithCertificatesAsync(mentorUserId)
            ?? throw new AppValidationException(_appStrings.MentorNotFound);

        var roleName = user.UserRoles.FirstOrDefault()?.Role.Name ?? string.Empty;
        if (!string.Equals(roleName, _appStrings.RoleMentor, StringComparison.Ordinal))
        {
            throw new AppValidationException(_appStrings.MentorRoleRequired);
        }

        return user;
    }

    private MentorProfileDto MapProfile(User mentor) =>
        new()
        {
            UserId = mentor.Id,
            Name = SkillOverlap.FormatFullName(mentor.FirstName, mentor.LastName),
            Email = mentor.Email,
            ContactNumber = mentor.ContactNumber,
            Skills = SkillOverlap.ParseSkillNames(mentor.Skills),
            YearsOfExperience = mentor.YearsOfExperience,
            Certificates = mentor.MentorCertificates
                .OrderBy(c => c.SkillName)
                .Select(c => new MentorCertificateSummaryDto
                {
                    Id = c.Id,
                    SkillName = c.SkillName,
                    FileName = c.FileName
                })
                .ToList()
        };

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
            // Best-effort cleanup; DB is source of truth after successful save.
        }
    }
}
