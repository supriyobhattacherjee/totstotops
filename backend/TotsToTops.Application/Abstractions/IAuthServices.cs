namespace TotsToTops.Application.Abstractions;

using TotsToTops.Domain.Entities;

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public sealed record AuthTokenResult(string Token, DateTimeOffset ExpiresAt);

public sealed record AuthenticatedStudentClaims(
    Guid StudentId,
    string Username,
    string Email,
    string FullName,
    bool MustChangePassword,
    bool OnboardingCompleted);

public interface ITokenService
{
    AuthTokenResult CreateStudentToken(Student student);
    AuthenticatedStudentClaims? ValidateStudentToken(string token);
}

public sealed record EmailSendResult(bool Sent, string StatusMessage);

public interface IEmailSender
{
    Task<EmailSendResult> SendStudentCredentialsAsync(
        string toEmail,
        string fullName,
        string username,
        string temporaryPassword,
        bool isPasswordReset = false,
        CancellationToken ct = default);
}
