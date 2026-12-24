namespace MentorMenteePlatform.Application.Constants;

public sealed class AppStrings : IAppStrings
{
    public const string RoleMentorName = "Mentor";
    public const string RoleMenteeName = "Mentee";

    public const string EmailRequiredMessage = "Email is required.";
    public const string PasswordRequiredMessage = "Password is required.";
    public const string NameRequiredMessage = "Full name is required.";
    public const string RoleRequiredMessage = "Role is required.";
    public const string InvalidEmailMessage = "Please enter a valid email address.";
    public const string InvalidCredentialsMessage = "Invalid email or password.";
    public const string EmailAlreadyRegisteredMessage = "An account with this email already exists.";
    public const string InvalidRoleMessage = "Role must be Mentor or Mentee.";
    public const string MenteeSkillsRequiredMessage = "Select at least one skill.";
    public const string MenteeSkillsTooManyMessage = "Select at most two skills.";
    public const string DuplicateSkillIdsMessage = "Skill selections must be unique.";
    public const string UnknownSkillIdsMessage = "One or more selected skills are invalid.";
    public const string MentorMustNotHaveSkillsMessage = "Mentor accounts cannot include skills.";

    public const int MinMenteeSkillCount = 1;
    public const int MaxMenteeSkillCount = 2;

    public string EmailRequired => EmailRequiredMessage;
    public string PasswordRequired => PasswordRequiredMessage;
    public string NameRequired => NameRequiredMessage;
    public string RoleRequired => RoleRequiredMessage;
    public string InvalidEmail => InvalidEmailMessage;
    public string InvalidCredentials => InvalidCredentialsMessage;
    public string EmailAlreadyRegistered => EmailAlreadyRegisteredMessage;
    public string InvalidRole => InvalidRoleMessage;
    public string MenteeSkillsRequired => MenteeSkillsRequiredMessage;
    public string MenteeSkillsTooMany => MenteeSkillsTooManyMessage;
    public string DuplicateSkillIds => DuplicateSkillIdsMessage;
    public string UnknownSkillIds => UnknownSkillIdsMessage;
    public string MentorMustNotHaveSkills => MentorMustNotHaveSkillsMessage;
    public string RoleMentor => RoleMentorName;
    public string RoleMentee => RoleMenteeName;
    public int MinMenteeSkills => MinMenteeSkillCount;
    public int MaxMenteeSkills => MaxMenteeSkillCount;
}
