namespace TotsToTops.Application.Dtos;

using TotsToTops.Domain.Enums;

public sealed record StudentDto(
    Guid Id,
    string FullName,
    string Email,
    string Username,
    Guid? BoardId,
    string? BoardName,
    Guid? ClassLevelId,
    string? ClassName,
    string? PhoneNumber,
    Gender Gender,
    DateOnly? DateOfBirth,
    string? ParentName,
    string? Address,
    bool IsActive,
    bool MustChangePassword,
    bool OnboardingCompleted,
    DateTimeOffset? PasswordChangedAt,
    DateTimeOffset? LastLoginAt,
    DateTimeOffset? CredentialsSentAt,
    string? CredentialsDeliveryStatus,
    EntityStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record CreateStudentRequest(
    string FullName,
    string Email,
    string? Username = null,
    string? Password = null,
    Guid? BoardId = null,
    Guid? ClassLevelId = null,
    bool SendEmail = true);

public sealed record CreateStudentResultDto(
    StudentDto Student,
    string Username,
    string TemporaryPassword,
    bool EmailSent,
    string EmailStatus);

public sealed record UpdateStudentByAdminRequest(
    string FullName,
    string Email,
    Guid? BoardId = null,
    Guid? ClassLevelId = null,
    bool IsActive = true);

public sealed record ResetStudentPasswordRequest(
    string? NewPassword = null,
    bool SendEmail = true);

public sealed record ResetStudentPasswordResultDto(
    Guid StudentId,
    string Username,
    string TemporaryPassword,
    bool EmailSent,
    string EmailStatus);

public sealed record StudentLoginRequest(
    string UsernameOrEmail,
    string Password);

public sealed record StudentLoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    StudentDto Student);

public sealed record CompleteFirstLoginRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword,
    string PhoneNumber,
    Gender Gender,
    DateOnly? DateOfBirth = null,
    string? ParentName = null,
    string? Address = null);

public sealed record UpdateStudentProfileRequest(
    string PhoneNumber,
    Gender Gender,
    DateOnly? DateOfBirth = null,
    string? ParentName = null,
    string? Address = null);
