namespace TotsToTops.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using TotsToTops.Application.Abstractions;
using TotsToTops.Domain.Common;
using TotsToTops.Domain.Entities;

public sealed class TotsToTopsDbContext : DbContext, ITotsToTopsDbContext
{
    public TotsToTopsDbContext(DbContextOptions<TotsToTopsDbContext> options) : base(options)
    {
    }

    public DbSet<Board> Boards => Set<Board>();
    public DbSet<ClassLevel> ClassLevels => Set<ClassLevel>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<SkillTag> SkillTags => Set<SkillTag>();
    public DbSet<QuestionSet> QuestionSets => Set<QuestionSet>();
    public DbSet<QuestionSetAssignment> QuestionSetAssignments => Set<QuestionSetAssignment>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<WorkflowGraph> WorkflowGraphs => Set<WorkflowGraph>();
    public DbSet<StudentAttempt> StudentAttempts => Set<StudentAttempt>();
    public DbSet<StudentAnswer> StudentAnswers => Set<StudentAnswer>();
    public DbSet<AttemptAttachment> AttemptAttachments => Set<AttemptAttachment>();
    public DbSet<Student> Students => Set<Student>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TotsToTopsDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampAuditing();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        StampAuditing();
        return base.SaveChanges();
    }

    private void StampAuditing()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAt == default) entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = null;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
