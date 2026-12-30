namespace TotsToTops.Domain.Entities;

using TotsToTops.Domain.Common;
using TotsToTops.Domain.Enums;

/// <summary>
/// Admin-provisioned student account with first-login password change
/// and demographic onboarding state.
/// </summary>
public sealed class Student : AuditableEntity
{
    // Basic details provided by admin at creation time
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public Guid? BoardId { get; set; }
    public Board? Board { get; set; }
    public Guid? ClassLevelId { get; set; }
    public ClassLevel? ClassLevel { get; set; }

    // Authentication & credential lifecycle
    public string PasswordHash { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; } = true;
    public DateTimeOffset? PasswordChangedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
    public bool IsActive { get; set; } = true;

    // Demographic details completed after first login
    public bool OnboardingCompleted { get; set; }
    public string? PhoneNumber { get; set; }
    public Gender Gender { get; set; } = Gender.Unspecified;
    public DateOnly? DateOfBirth { get; set; }
    public string? ParentName { get; set; }
    public string? Address { get; set; }

    // Credential sharing audit
    public DateTimeOffset? CredentialsSentAt { get; set; }
    public string? CredentialsDeliveryStatus { get; set; }

    public ICollection<QuestionSetAssignment> Assignments { get; set; } = new List<QuestionSetAssignment>();
}
