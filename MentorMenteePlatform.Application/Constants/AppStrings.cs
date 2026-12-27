namespace MentorMenteePlatform.Application.Constants;

public sealed class AppStrings : IAppStrings
{
    public const string RoleMentorName = "Mentor";
    public const string RoleMenteeName = "Mentee";

    public const string EmailRequiredMessage = "Email is required.";
    public const string PasswordRequiredMessage = "Password is required.";
    public const string PasswordTooShortMessage = "Password must be at least 8 characters.";
    public const string NameRequiredMessage = "Full name is required.";
    public const string RoleRequiredMessage = "Role is required.";
    public const string ContactNumberRequiredMessage = "Contact number is required.";
    public const string InvalidContactNumberMessage = "Enter a valid 10-digit contact number.";
    public const string InvalidEmailMessage = "Please enter a valid email address.";
    public const string ContactNumberPattern = @"^\d{10}$";
    public const string InvalidCredentialsMessage = "Invalid email or password.";
    public const string EmailAlreadyRegisteredMessage =
        "Unable to complete registration with the provided details.";
    public const int PasswordMinLength = 8;
    public const string InvalidRoleMessage = "Role must be Mentor or Mentee.";
    public const string MenteeSkillsRequiredMessage = "Select at least one skill.";
    public const string MenteeSkillsTooManyMessage = "Select at most two skills.";
    public const string DuplicateSkillIdsMessage = "Skill selections must be unique.";
    public const string UnknownSkillIdsMessage = "One or more selected skills are invalid.";
    public const string MentorSkillsRequiredMessage = "Select at least one skill.";
    public const string DuplicateMentorSkillsMessage = "Skill selections must be unique.";
    public const string MentorExperienceInvalidMessage = "Experience must be more than 5 years.";
    public const string MentorCertificatesRequiredMessage = "Upload a verified certificate for each skill.";
    public const string InvalidCertificateUploadMessage = "One or more certificate uploads are invalid.";
    public const string CertificateSkillMismatchMessage = "A certificate does not match its skill.";
    public const string CertificateNotVerifiedMessage = "Every certificate must be verified before registration.";
    public const string CertificateAlreadyUsedMessage = "A certificate upload has already been used.";
    public const string InvalidCertificateFileMessage = "Only PDF, JPG, and PNG files are allowed.";
    public const string CertificateFileTooLargeMessage = "Certificate files must be 5 MB or smaller.";
    public const string IncorrectCertificateMessage = "Please upload the correct certificate.";
    public const string CertificateVerificationUnavailableMessage =
        "Verification is unavailable. Please try again.";
    public const string AccountNotActiveMessage =
        "Your account is not active. Complete mentor onboarding or contact support.";
    public const string QuizRequiresPendingStatusMessage =
        "Finish mentor registration before starting the skill quiz.";
    public const string QuizCreateFailedMessage = "Unable to create the quiz. Please try again.";
    public const string QuizIncompleteMessage = "Answer all questions before submitting.";
    public const string QuizAlreadySubmittedMessage = "This quiz has already been submitted.";
    public const string QuizNotFoundMessage = "No quiz was found for this account.";
    public const string QuizDeleteNotAllowedMessage = "Registration can only be closed after a failed quiz.";
    public const string QuizDeleteFailedMessage = "Could not delete your registration. Please try again.";
    public const string QuizPassedMessage = "Congratulations! You passed the skill quiz.";
    public const string QuizFailedMessage = "You did not pass the skill quiz.";
    public const string MenteeNotFoundMessage = "Mentee account was not found.";
    public const string MenteeRoleRequiredMessage = "This action is only available to mentees.";
    public const string MentorNotFoundMessage = "Mentor account was not found.";
    public const string MentorRoleRequiredMessage = "This action is only available to mentors.";
    public const string MenteeRequestNotFoundMessage = "The mentee request was not found.";
    public const string MenteeRequestNotPendingMessage = "Only pending requests can be accepted.";
    public const string MentorCertificateNotFoundMessage = "Certificate was not found.";
    public const string MentorNewSkillCertificateRequiredMessage =
        "Upload a verified certificate for each newly added skill.";
    public const string MentorUserIdRequiredMessage = "Mentor is required.";
    public const string MentorshipRequestDuplicateMessage =
        "You already have a pending request to this mentor.";
    public const string MentorshipAlreadyMatchedMessage =
        "You already have an active mentor.";
    public const string MentorshipRequestTargetInvalidMessage =
        "That mentor is not available for requests.";
    public const string MentorshipAcceptConflictMessage =
        "This mentee already has an active mentor.";
    public const string NotificationNewRequestMessage = "{0} sent you a mentorship request.";
    public const string NotificationRequestAcceptedMessage =
        "{0} accepted your mentorship request.";
    public const string NotificationRequestRejectedMessage =
        "{0} rejected your mentorship request.";
    public const string NotificationSessionScheduledMessage =
        "{0} scheduled a session: {1}.";
    public const string NotificationSessionRescheduledMessage =
        "{0} rescheduled a session: {1}.";
    public const string NotificationFeedbackSubmittedToSenderMessage =
        "Your feedback for {0} was submitted successfully. Meeting ID: {1}.";
    public const string NotificationFeedbackReceivedMessage =
        "{0} has submitted feedback for you. Meeting ID: {1}.";
    public const string SessionNotFoundMessage = "Session not found.";
    public const string SessionTopicRequiredMessage = "Meeting topic is required.";
    public const string SessionStartMustBeFutureMessage =
        "Start time must be in the future.";
    public const string SessionDurationInvalidMessage =
        "Duration must be greater than zero.";
    public const string SessionDurationTooLongMessage =
        "Duration must be 240 minutes or less.";
    public const string SessionAlreadyEndedMessage =
        "This session has already ended and cannot be rescheduled.";
    public const string NotificationSessionCancelledMessage =
        "{0} cancelled a session: {1}.";
    public const string PendingUploadLimitExceededMessage =
        "Too many certificate uploads in progress. Please try again later.";
    public const string SessionMenteesRequiredMessage =
        "Select at least one mentee.";
    public const string SessionMenteeDuplicateMessage =
        "Mentee selections must be unique.";
    public const string SessionMenteeNotAcceptedMessage =
        "Each mentee must be one of your accepted mentees.";
    public const string SessionOnlineLinkRequiredMessage =
        "A valid https meeting link is required for online sessions.";
    public const string SessionOfflineMustNotHaveLinkMessage =
        "Offline sessions cannot include a meeting link.";
    public const string SessionTimeConflictMessage =
        "You have another session in this time slot. Please select a different time.";
    public const string SessionMeetingTypeInvalidMessage =
        "Meeting type must be Online or Offline.";
    public const string FeedbackHistoryEmptyMessage = "No feedback received yet";
    public const string FeedbackSessionNotEndedMessage =
        "Feedback can only be submitted after the session has ended.";
    public const string FeedbackRatingInvalidMessage = "Rating must be between 1 and 5.";
    public const string FeedbackCommentRequiredMessage = "Comment is required.";
    public const string FeedbackCommentTooLongMessage =
        "Comment must be 500 characters or fewer.";
    public const string FeedbackAlreadySubmittedMessage =
        "Feedback for this session has already been submitted.";
    public const string FeedbackNotParticipantMessage =
        "You can only submit feedback for sessions you participated in.";
    public const string FeedbackTargetInvalidMessage =
        "The selected mentee was not part of this session.";
    public const int FeedbackCommentMaxLength = 500;
    public const int FeedbackRatingMin = 1;
    public const int FeedbackRatingMax = 5;
    public const int DefaultSessionDurationMinutes = 30;
    public const int MaxSessionDurationMinutes = 240;

    public const string MentorRequestStateNone = "None";
    public const string MentorRequestStatePending = "Pending";
    public const string MentorRequestStateYourMentor = "YourMentor";

    public const int MinMenteeSkillCount = 1;
    public const int MaxMenteeSkillCount = 2;
    public const int ContactNumberLength = 10;
    public const int RecommendedMentorsLimit = 3;
    public const int DefaultMentorRating = 3;

    public string EmailRequired => EmailRequiredMessage;
    public string PasswordRequired => PasswordRequiredMessage;
    public string PasswordTooShort => PasswordTooShortMessage;
    public string NameRequired => NameRequiredMessage;
    public string RoleRequired => RoleRequiredMessage;
    public string ContactNumberRequired => ContactNumberRequiredMessage;
    public string InvalidContactNumber => InvalidContactNumberMessage;
    public string InvalidEmail => InvalidEmailMessage;
    public string InvalidCredentials => InvalidCredentialsMessage;
    public string EmailAlreadyRegistered => EmailAlreadyRegisteredMessage;
    public string InvalidRole => InvalidRoleMessage;
    public string MenteeSkillsRequired => MenteeSkillsRequiredMessage;
    public string MenteeSkillsTooMany => MenteeSkillsTooManyMessage;
    public string DuplicateSkillIds => DuplicateSkillIdsMessage;
    public string UnknownSkillIds => UnknownSkillIdsMessage;
    public string MentorSkillsRequired => MentorSkillsRequiredMessage;
    public string DuplicateMentorSkills => DuplicateMentorSkillsMessage;
    public string MentorExperienceInvalid => MentorExperienceInvalidMessage;
    public string MentorCertificatesRequired => MentorCertificatesRequiredMessage;
    public string InvalidCertificateUpload => InvalidCertificateUploadMessage;
    public string CertificateSkillMismatch => CertificateSkillMismatchMessage;
    public string CertificateNotVerified => CertificateNotVerifiedMessage;
    public string CertificateAlreadyUsed => CertificateAlreadyUsedMessage;
    public string InvalidCertificateFile => InvalidCertificateFileMessage;
    public string CertificateFileTooLarge => CertificateFileTooLargeMessage;
    public string IncorrectCertificate => IncorrectCertificateMessage;
    public string CertificateVerificationUnavailable => CertificateVerificationUnavailableMessage;
    public string AccountNotActive => AccountNotActiveMessage;
    public string QuizRequiresPendingStatus => QuizRequiresPendingStatusMessage;
    public string QuizCreateFailed => QuizCreateFailedMessage;
    public string QuizIncomplete => QuizIncompleteMessage;
    public string QuizAlreadySubmitted => QuizAlreadySubmittedMessage;
    public string QuizNotFound => QuizNotFoundMessage;
    public string QuizDeleteNotAllowed => QuizDeleteNotAllowedMessage;
    public string QuizDeleteFailed => QuizDeleteFailedMessage;
    public string QuizPassMessage => QuizPassedMessage;
    public string QuizFailMessage => QuizFailedMessage;
    public string MenteeNotFound => MenteeNotFoundMessage;
    public string MenteeRoleRequired => MenteeRoleRequiredMessage;
    public string MentorNotFound => MentorNotFoundMessage;
    public string MentorRoleRequired => MentorRoleRequiredMessage;
    public string MenteeRequestNotFound => MenteeRequestNotFoundMessage;
    public string MenteeRequestNotPending => MenteeRequestNotPendingMessage;
    public string MentorCertificateNotFound => MentorCertificateNotFoundMessage;
    public string MentorNewSkillCertificateRequired => MentorNewSkillCertificateRequiredMessage;
    public string MentorUserIdRequired => MentorUserIdRequiredMessage;
    public string MentorshipRequestDuplicate => MentorshipRequestDuplicateMessage;
    public string MentorshipAlreadyMatched => MentorshipAlreadyMatchedMessage;
    public string MentorshipRequestTargetInvalid => MentorshipRequestTargetInvalidMessage;
    public string MentorshipAcceptConflict => MentorshipAcceptConflictMessage;
    public string NotificationNewRequestTemplate => NotificationNewRequestMessage;
    public string NotificationRequestAcceptedTemplate => NotificationRequestAcceptedMessage;
    public string NotificationRequestRejectedTemplate => NotificationRequestRejectedMessage;
    public string NotificationSessionScheduledTemplate => NotificationSessionScheduledMessage;
    public string NotificationSessionRescheduledTemplate => NotificationSessionRescheduledMessage;
    public string NotificationFeedbackSubmittedToSenderTemplate =>
        NotificationFeedbackSubmittedToSenderMessage;
    public string NotificationFeedbackReceivedTemplate => NotificationFeedbackReceivedMessage;
    public string SessionNotFound => SessionNotFoundMessage;
    public string SessionTopicRequired => SessionTopicRequiredMessage;
    public string SessionStartMustBeFuture => SessionStartMustBeFutureMessage;
    public string SessionDurationInvalid => SessionDurationInvalidMessage;
    public string SessionDurationTooLong => SessionDurationTooLongMessage;
    public string SessionAlreadyEnded => SessionAlreadyEndedMessage;
    public string NotificationSessionCancelledTemplate => NotificationSessionCancelledMessage;
    public string PendingUploadLimitExceeded => PendingUploadLimitExceededMessage;
    public string SessionMenteesRequired => SessionMenteesRequiredMessage;
    public string SessionMenteeDuplicate => SessionMenteeDuplicateMessage;
    public string SessionMenteeNotAccepted => SessionMenteeNotAcceptedMessage;
    public string SessionOnlineLinkRequired => SessionOnlineLinkRequiredMessage;
    public string SessionOfflineMustNotHaveLink => SessionOfflineMustNotHaveLinkMessage;
    public string SessionTimeConflict => SessionTimeConflictMessage;
    public string SessionMeetingTypeInvalid => SessionMeetingTypeInvalidMessage;
    public string FeedbackHistoryEmpty => FeedbackHistoryEmptyMessage;
    public string FeedbackSessionNotEnded => FeedbackSessionNotEndedMessage;
    public string FeedbackRatingInvalid => FeedbackRatingInvalidMessage;
    public string FeedbackCommentRequired => FeedbackCommentRequiredMessage;
    public string FeedbackCommentTooLong => FeedbackCommentTooLongMessage;
    public string FeedbackAlreadySubmitted => FeedbackAlreadySubmittedMessage;
    public string FeedbackNotParticipant => FeedbackNotParticipantMessage;
    public string FeedbackTargetInvalid => FeedbackTargetInvalidMessage;
    public int FeedbackCommentMaxChars => FeedbackCommentMaxLength;
    public int DefaultSessionDuration => DefaultSessionDurationMinutes;
    public int MaxSessionDuration => MaxSessionDurationMinutes;
    public int MinPasswordLength => PasswordMinLength;
    public string RoleMentor => RoleMentorName;
    public string RoleMentee => RoleMenteeName;
    public int MinMenteeSkills => MinMenteeSkillCount;
    public int MaxMenteeSkills => MaxMenteeSkillCount;
    public int ContactNumberDigitCount => ContactNumberLength;
    public int RecommendedMentorsMax => RecommendedMentorsLimit;
    public int DefaultMentorStarRating => DefaultMentorRating;
}
