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

    [Required(ErrorMessage = AppStrings.PasswordRequiredMessage)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = AppStrings.RoleRequiredMessage)]
    public string Role { get; set; } = string.Empty;

    public List<int> SkillIds { get; set; } = [];
}
