namespace MentorMenteePlatform.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Skills { get; set; } = string.Empty;
    public int? YearsOfExperience { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<MentorCertificate> MentorCertificates { get; set; } = new List<MentorCertificate>();
}
