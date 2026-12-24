using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;
using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Exceptions;
using MentorMenteePlatform.Application.Interfaces;
using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IMenteeSkillRepository _menteeSkillRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IAppStrings _appStrings;

    public AuthService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IMenteeSkillRepository menteeSkillRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IAppStrings appStrings)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _menteeSkillRepository = menteeSkillRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _appStrings = appStrings;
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

        return LoginResult.Succeeded(BuildAuthResponse(user, roleName));
    }

    public async Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request)
    {
        var roleName = NormalizeRole(request.Role);
        var role = await _roleRepository.GetByNameAsync(roleName)
            ?? throw new AppValidationException(_appStrings.InvalidRole);

        if (await _userRepository.ExistsByEmailAsync(request.Email))
        {
            throw new ConflictException(_appStrings.EmailAlreadyRegistered);
        }

        var selectedSkills = await ResolveSkillsForRoleAsync(roleName, request.SkillIds);
        var (firstName, lastName) = NameSplitter.SplitFullName(request.Name);

        var user = new User
        {
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            FirstName = firstName,
            LastName = lastName,
            Skills = string.Join(", ", selectedSkills.Select(s => s.Name))
        };

        var created = await _userRepository.CreateWithRoleAsync(user, role.Id);
        return BuildAuthResponse(created, roleName);
    }

    private async Task<IReadOnlyList<MenteeSkill>> ResolveSkillsForRoleAsync(
        string roleName,
        IReadOnlyList<int> skillIds)
    {
        var distinctIds = skillIds.Distinct().ToList();

        if (string.Equals(roleName, _appStrings.RoleMentor, StringComparison.OrdinalIgnoreCase))
        {
            if (skillIds.Count > 0)
            {
                throw new AppValidationException(_appStrings.MentorMustNotHaveSkills);
            }

            return [];
        }

        if (distinctIds.Count < _appStrings.MinMenteeSkills)
        {
            throw new AppValidationException(_appStrings.MenteeSkillsRequired);
        }

        if (distinctIds.Count > _appStrings.MaxMenteeSkills)
        {
            throw new AppValidationException(_appStrings.MenteeSkillsTooMany);
        }

        if (distinctIds.Count != skillIds.Count)
        {
            throw new AppValidationException(_appStrings.DuplicateSkillIds);
        }

        var skills = await _menteeSkillRepository.GetByIdsAsync(distinctIds);
        if (skills.Count != distinctIds.Count)
        {
            throw new AppValidationException(_appStrings.UnknownSkillIds);
        }

        return skills;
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

    private LoginResponseDto BuildAuthResponse(User user, string roleName) =>
        new()
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Role = roleName,
            Token = _jwtTokenGenerator.GenerateToken(user, roleName)
        };
}
