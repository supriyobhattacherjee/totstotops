namespace TotsToTops.Application.Abstractions;

using Microsoft.EntityFrameworkCore;
using TotsToTops.Domain.Entities;

/// <summary>
/// Persistence abstraction exposed to the Application layer.
/// Infrastructure's EF Core DbContext implements this; Application services
/// depend only on this interface (Clean/Onion dependency rule).
/// </summary>
public interface ITotsToTopsDbContext
{
    DbSet<Board> Boards { get; }
    DbSet<ClassLevel> ClassLevels { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<SkillTag> SkillTags { get; }
    DbSet<QuestionSet> QuestionSets { get; }
    DbSet<QuestionSetAssignment> QuestionSetAssignments { get; }
    DbSet<Question> Questions { get; }
    DbSet<WorkflowGraph> WorkflowGraphs { get; }
    DbSet<StudentAttempt> StudentAttempts { get; }
    DbSet<StudentAnswer> StudentAnswers { get; }
    DbSet<AttemptAttachment> AttemptAttachments { get; }
    DbSet<Student> Students { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
