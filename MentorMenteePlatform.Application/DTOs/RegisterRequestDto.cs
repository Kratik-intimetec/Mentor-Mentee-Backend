using System.ComponentModel.DataAnnotations;
using MentorMenteePlatform.Application.Constants;

namespace MentorMenteePlatform.Application.DTOs;

public class RegisterRequestDto
{
    [Required(ErrorMessage = AppStrings.NameRequiredMessage)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = AppStrings.EmailRequiredMessage)]
    [EmailAddress(ErrorMessage = AppStrings.InvalidEmailMessage)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = AppStrings.ContactNumberRequiredMessage)]
    [RegularExpression(AppStrings.ContactNumberPattern, ErrorMessage = AppStrings.InvalidContactNumberMessage)]
    public string ContactNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = AppStrings.PasswordRequiredMessage)]
    [MinLength(AppStrings.PasswordMinLength, ErrorMessage = AppStrings.PasswordTooShortMessage)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = AppStrings.RoleRequiredMessage)]
    public string Role { get; set; } = string.Empty;

    /// <summary>Mentee catalog skill ids (1–2).</summary>
    public List<int> SkillIds { get; set; } = [];

    /// <summary>Mentor skill names (catalog or custom Other).</summary>
    public List<string> Skills { get; set; } = [];

    public List<Guid> CertificateUploadIds { get; set; } = [];

    public int? YearsOfExperience { get; set; }
}
