namespace TotsToTops.Domain.Entities;

using TotsToTops.Domain.Common;

/// <summary>Education board, e.g. ICSE or CBSE. Seeded/admin-managed, never hardcoded in clients.</summary>
public sealed class Board : AuditableEntity
{
    public string Code { get; set; } = string.Empty; // ICSE | CBSE
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
    public ICollection<WorkflowGraph> WorkflowGraphs { get; set; } = new List<WorkflowGraph>();
}

/// <summary>Class/grade level, e.g. Class 1, Class 2. Extensible via <see cref="Grade"/>.</summary>
public sealed class ClassLevel : AuditableEntity
{
    public string Name { get; set; } = string.Empty; // Class 1
    public int Grade { get; set; } // 1, 2, ...
    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
    public ICollection<WorkflowGraph> WorkflowGraphs { get; set; } = new List<WorkflowGraph>();
}

/// <summary>A subject offered for one board + class, e.g. CBSE / Class 1 / Mathematics.</summary>
public sealed class Subject : AuditableEntity
{
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public Guid ClassLevelId { get; set; }
    public ClassLevel ClassLevel { get; set; } = null!;
    public string Code { get; set; } = string.Empty; // MATH, ENG, EVS
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public ICollection<SkillTag> SkillTags { get; set; } = new List<SkillTag>();
    public ICollection<QuestionSet> QuestionSets { get; set; } = new List<QuestionSet>();
    public ICollection<WorkflowGraph> WorkflowGraphs { get; set; } = new List<WorkflowGraph>();
}

/// <summary>Micro-skill within a subject, e.g. 2-digit-carry-addition, vowel-sounds.</summary>
public sealed class SkillTag : AuditableEntity
{
    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public string Code { get; set; } = string.Empty; // slug, unique per subject
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<Question> Questions { get; set; } = new List<Question>();
}
