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
    string MentorSkillsRequired { get; }
    string DuplicateMentorSkills { get; }
    string MentorExperienceInvalid { get; }
    string MentorCertificatesRequired { get; }
    string InvalidCertificateUpload { get; }
    string CertificateSkillMismatch { get; }
    string CertificateNotVerified { get; }
    string CertificateAlreadyUsed { get; }
    string InvalidCertificateFile { get; }
    string CertificateFileTooLarge { get; }
    string IncorrectCertificate { get; }
    string CertificateVerificationUnavailable { get; }
    string AccountNotActive { get; }
    string QuizRequiresPendingStatus { get; }
    string QuizCreateFailed { get; }
    string QuizIncomplete { get; }
    string QuizAlreadySubmitted { get; }
    string QuizNotFound { get; }
    string QuizDeleteNotAllowed { get; }
    string QuizDeleteFailed { get; }
    string QuizPassMessage { get; }
    string QuizFailMessage { get; }
    string MenteeNotFound { get; }
    string MenteeRoleRequired { get; }
    string MentorNotFound { get; }
    string MentorRoleRequired { get; }
    string MenteeRequestNotFound { get; }
    string MenteeRequestNotPending { get; }
    string MentorCertificateNotFound { get; }
    string MentorNewSkillCertificateRequired { get; }
    string RoleMentor { get; }
    string RoleMentee { get; }
    int MinMenteeSkills { get; }
    int MaxMenteeSkills { get; }
}
