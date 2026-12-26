using System.ComponentModel.DataAnnotations;
using MentorMenteePlatform.Application.Constants;

namespace MentorMenteePlatform.Application.DTOs;

public class LoginRequestDto
{
    [Required(ErrorMessage = AppStrings.EmailRequiredMessage)]
    [EmailAddress(ErrorMessage = AppStrings.InvalidEmailMessage)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = AppStrings.PasswordRequiredMessage)]
    public string Password { get; set; } = string.Empty;
}
