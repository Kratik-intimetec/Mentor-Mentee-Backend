namespace MentorMenteePlatform.Application.Constants;

public interface IAppStrings
{
    string EmailRequired { get; }
    string PasswordRequired { get; }
    string NameRequired { get; }
    string RoleRequired { get; }
    string InvalidEmail { get; }
    string InvalidCredentials { get; }
    string EmailAlreadyRegistered { get; }
    string InvalidRole { get; }
    string MenteeSkillsRequired { get; }
    string MenteeSkillsTooMany { get; }
    string DuplicateSkillIds { get; }
    string UnknownSkillIds { get; }
    string MentorMustNotHaveSkills { get; }
    string RoleMentor { get; }
    string RoleMentee { get; }
    int MinMenteeSkills { get; }
    int MaxMenteeSkills { get; }
}
