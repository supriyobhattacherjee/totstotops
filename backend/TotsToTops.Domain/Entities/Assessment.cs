namespace TotsToTops.Domain.Entities;

using TotsToTops.Domain.Common;
using TotsToTops.Domain.Enums;

/// <summary>Admin-authored set of questions rendered by SurveyJS on the client.</summary>
public sealed class QuestionSet : AuditableEntity
{
    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Easy;
    public QuestionSetType Type { get; set; } = QuestionSetType.Main;
    /// <summary>SurveyJS survey JSON schema (pages/elements metadata) as stored JSON.</summary>
    public string? SurveyJsSchemaJson { get; set; }
    public int? TimeLimitMinutes { get; set; }
    /// <summary>Passing threshold, 0-100 percent.</summary>
    public int PassingThresholdPercent { get; set; } = 60;
    /// <summary>When true, students can upload answer sheet files (e.g. photos/PDFs of written answers).</summary>
    public bool AllowsFileUpload { get; set; }
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<StudentAttempt> Attempts { get; set; } = new List<StudentAttempt>();
    public ICollection<QuestionSetAssignment> Assignments { get; set; } = new List<QuestionSetAssignment>();
}

/// <summary>Explicit admin assignment granting a student permission to view and attempt a question set.</summary>
public sealed class QuestionSetAssignment : AuditableEntity
{
    public Guid QuestionSetId { get; set; }
    public QuestionSet QuestionSet { get; set; } = null!;
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Single authored question belonging to a set and tagged with one micro-skill.</summary>
public sealed class Question : AuditableEntity
{
    public Guid QuestionSetId { get; set; }
    public QuestionSet QuestionSet { get; set; } = null!;
    public Guid SkillTagId { get; set; }
    public SkillTag SkillTag { get; set; } = null!;
    public string PromptText { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? AudioUrl { get; set; }
    /// <summary>SurveyJS question element JSON (type, name, choices, ...) as stored JSON.</summary>
    public string SurveyJsQuestionJson { get; set; } = string.Empty;
    public string? HintText { get; set; }
    public string? ExplanationText { get; set; }
    /// <summary>Answer options as a JSON array, e.g. [{"value":"a","text":"8"}].</summary>
    public string OptionsJson { get; set; } = "[]";
    /// <summary>Correct answer as JSON (scalar or array, matching the SurveyJS question type).</summary>
    public string CorrectAnswerJson { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Easy;
    public QuestionType Type { get; set; } = QuestionType.MultipleChoice;
    public int DisplayOrder { get; set; }
    public int Points { get; set; } = 1;
    public ICollection<StudentAnswer> Answers { get; set; } = new List<StudentAnswer>();
    public ICollection<AttemptAttachment> Attachments { get; set; } = new List<AttemptAttachment>();
}

/// <summary>Visual remediation workflow (ngx-vflow) scoped to board + class + subject.</summary>
public sealed class WorkflowGraph : AuditableEntity
{
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public Guid ClassLevelId { get; set; }
    public ClassLevel ClassLevel { get; set; } = null!;
    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    /// <summary>ngx-vflow nodes as stored JSON.</summary>
    public string NodesJson { get; set; } = "[]";
    /// <summary>ngx-vflow edges as stored JSON.</summary>
    public string EdgesJson { get; set; } = "[]";
    /// <summary>Optimistic-concurrency / authoring version, incremented on each save.</summary>
    public int Version { get; set; } = 1;
}
