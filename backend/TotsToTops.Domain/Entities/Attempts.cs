namespace TotsToTops.Domain.Entities;

using TotsToTops.Domain.Common;
using TotsToTops.Domain.Enums;

/// <summary>One student's run through a question set.</summary>
public sealed class StudentAttempt : AuditableEntity
{
    /// <summary>Student identity (auth user id). Kept as Guid until the identity model lands.</summary>
    public Guid StudentId { get; set; }
    public string? StudentDisplayName { get; set; }
    public Guid QuestionSetId { get; set; }
    public QuestionSet QuestionSet { get; set; } = null!;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public decimal? ScorePercent { get; set; }
    public bool? IsPassed { get; set; }
    public bool RequiresManualReview { get; set; }
    public int PendingReviewCount { get; set; }
    public ICollection<StudentAnswer> Answers { get; set; } = new List<StudentAnswer>();
    public ICollection<AttemptAttachment> Attachments { get; set; } = new List<AttemptAttachment>();
}

/// <summary>One answer inside an attempt, with timing and behavioural flag.</summary>
public sealed class StudentAnswer : AuditableEntity
{
    public Guid StudentAttemptId { get; set; }
    public StudentAttempt StudentAttempt { get; set; } = null!;
    public Guid QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    /// <summary>Selected answer as submitted by SurveyJS (JSON scalar/array, stored verbatim).</summary>
    public string? SelectedAnswer { get; set; }
    public bool IsCorrect { get; set; }
    public bool RequiresManualReview { get; set; }
    public int TimeSpentMs { get; set; }
    public bool HintUsed { get; set; }
    public AnswerFlag Flag { get; set; } = AnswerFlag.Normal;
}

/// <summary>File uploaded by a student for theoretical/written answers in an attempt.</summary>
public sealed class AttemptAttachment : AuditableEntity
{
    public Guid StudentAttemptId { get; set; }
    public StudentAttempt StudentAttempt { get; set; } = null!;
    /// <summary>Optional theoretical question this attachment answers; null means a general paper answer sheet.</summary>
    public Guid? QuestionId { get; set; }
    public Question? Question { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string StoragePath { get; set; } = string.Empty;
}
