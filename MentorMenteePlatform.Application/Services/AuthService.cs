using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Domain.Entities;
using MentorMenteePlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MentorMenteePlatform.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IMenteeSkillRepository _menteeSkillRepository;
    private readonly IPendingCertificateStore _pendingCertificateStore;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IAppStrings _appStrings;
    private readonly MentorOnboardingOptions _mentorOptions;

    public AuthService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IMenteeSkillRepository menteeSkillRepository,
        IPendingCertificateStore pendingCertificateStore,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IAppStrings appStrings,
        IOptions<MentorOnboardingOptions> mentorOptions)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _menteeSkillRepository = menteeSkillRepository;
        _pendingCertificateStore = pendingCertificateStore;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _appStrings = appStrings;
        _mentorOptions = mentorOptions.Value;
    }

    public async Task<LoginResult> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        var passwordHash = user?.PasswordHash ?? _passwordHasher.TimingSafeDummyHash;
        var passwordValid = _passwordHasher.Verify(request.Password, passwordHash);

        if (user is null || !passwordValid)
        {
            return LoginResult.Failed(_appStrings.InvalidCredentials);
        }

        var roleName = user.UserRoles.FirstOrDefault()?.Role.Name ?? string.Empty;

        if (user.Status == UserStatus.PendingQuiz)
        {
            return LoginResult.Succeeded(BuildQuizAuthResponse(user, roleName));
        }

        if (user.Status != UserStatus.Active)
        {
            return LoginResult.Failed(_appStrings.AccountNotActive);
        }

        return LoginResult.Succeeded(BuildAuthResponse(user, roleName, TokenPurposes.Access));
    }

    public async Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request)
    {
        EnsureValidContactNumber(request.ContactNumber);

        var roleName = NormalizeRole(request.Role);
        var role = await _roleRepository.GetByNameAsync(roleName)
            ?? throw new AppValidationException(_appStrings.InvalidRole);

        if (await _userRepository.ExistsByEmailAsync(request.Email))
        {
            throw new ConflictException(_appStrings.EmailAlreadyRegistered);
        }

        var (firstName, lastName) = NameSplitter.SplitFullName(request.Name);

        if (string.Equals(roleName, _appStrings.RoleMentor, StringComparison.Ordinal))
        {
            return await RegisterMentorAsync(request, role.Id, firstName, lastName);
        }

        return await RegisterMenteeAsync(request, role.Id, firstName, lastName);
    }

    private async Task<LoginResponseDto> RegisterMenteeAsync(
        RegisterRequestDto request,
        int roleId,
        string firstName,
        string lastName)
    {
        var selectedSkills = await MenteeSkillSelection.ResolveAsync(
            request.SkillIds,
            _menteeSkillRepository,
            _appStrings);
        var user = new User
        {
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            FirstName = firstName,
            LastName = lastName,
            ContactNumber = request.ContactNumber,
            Skills = MenteeSkillSelection.ToCsv(selectedSkills),
            YearsOfExperience = null,
            Status = UserStatus.Active,
            CreatedAtUtc = DateTime.UtcNow
        };

        try
        {
            var created = await _userRepository.CreateWithRoleAsync(user, roleId);
            return BuildAuthResponse(created, _appStrings.RoleMentee, TokenPurposes.Access);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException(_appStrings.EmailAlreadyRegistered);
        }
    }

    private async Task<LoginResponseDto> RegisterMentorAsync(
        RegisterRequestDto request,
        int roleId,
        string firstName,
        string lastName)
    {
        var skillNames = NormalizeMentorSkills(request.Skills);
        ValidateMentorExperience(request.YearsOfExperience);
        var pendingUploads = ResolveMentorUploads(skillNames, request.CertificateUploadIds);

        var user = new User
        {
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            FirstName = firstName,
            LastName = lastName,
            ContactNumber = request.ContactNumber,
            Skills = string.Join(", ", skillNames),
            YearsOfExperience = request.YearsOfExperience,
            Status = UserStatus.PendingQuiz,
            CreatedAtUtc = DateTime.UtcNow
        };

        var certificates = new List<MentorCertificate>();
        try
        {
            foreach (var upload in pendingUploads)
            {
                var permanentPath = await _pendingCertificateStore.PromoteToPermanentAsync(upload.Id);
                certificates.Add(new MentorCertificate
                {
                    SkillName = upload.SkillName,
                    FileName = upload.OriginalFileName,
                    FilePath = permanentPath,
                    ContentType = upload.ContentType,
                    UploadedAt = DateTime.UtcNow
                });
                _pendingCertificateStore.MarkConsumed(upload.Id);
            }

            var created = await _userRepository.CreateWithRoleAsync(user, roleId, certificates);
            return BuildQuizAuthResponse(created, _appStrings.RoleMentor);
        }
        catch (DbUpdateException)
        {
            foreach (var certificate in certificates)
            {
                _pendingCertificateStore.TryDeleteFile(certificate.FilePath);
            }

            throw new ConflictException(_appStrings.EmailAlreadyRegistered);
        }
        catch
        {
            foreach (var certificate in certificates)
            {
                _pendingCertificateStore.TryDeleteFile(certificate.FilePath);
            }

            throw;
        }
    }

    private List<string> NormalizeMentorSkills(IReadOnlyList<string> skills)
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

    private void ValidateMentorExperience(int? yearsOfExperience)
    {
        if (yearsOfExperience is null
            || yearsOfExperience.Value <= _mentorOptions.MinYearsOfExperienceExclusive)
        {
            throw new AppValidationException(_appStrings.MentorExperienceInvalid);
        }
    }

    private IReadOnlyList<PendingCertificateUpload> ResolveMentorUploads(
        IReadOnlyList<string> skillNames,
        IReadOnlyList<Guid> uploadIds)
    {
        if (uploadIds.Count != skillNames.Count)
        {
            throw new AppValidationException(_appStrings.MentorCertificatesRequired);
        }

        if (uploadIds.Distinct().Count() != uploadIds.Count)
        {
            throw new AppValidationException(_appStrings.InvalidCertificateUpload);
        }

        var uploads = new List<PendingCertificateUpload>();
        var remainingSkills = skillNames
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
            throw new AppValidationException(_appStrings.MentorCertificatesRequired);
        }

        return uploads;
    }

    private void EnsureValidContactNumber(string? contactNumber)
    {
        var error = ContactNumberValidator.Validate(contactNumber, _appStrings);
        if (error is not null)
        {
            throw new AppValidationException(error);
        }
    }

    private string NormalizeRole(string role)
    {
        if (string.Equals(role, _appStrings.RoleMentor, StringComparison.OrdinalIgnoreCase))
        {
            return _appStrings.RoleMentor;
        }

        if (string.Equals(role, _appStrings.RoleMentee, StringComparison.OrdinalIgnoreCase))
        {
            return _appStrings.RoleMentee;
        }

        throw new AppValidationException(_appStrings.InvalidRole);
    }

    private LoginResponseDto BuildAuthResponse(User user, string roleName, string tokenPurpose) =>
        new()
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Role = roleName,
            Token = _jwtTokenGenerator.GenerateToken(user, roleName),
            TokenPurpose = tokenPurpose
        };

    private LoginResponseDto BuildQuizAuthResponse(User user, string roleName) =>
        new()
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Role = roleName,
            Token = _jwtTokenGenerator.GenerateQuizToken(user, roleName),
            TokenPurpose = TokenPurposes.Quiz
        };
}
