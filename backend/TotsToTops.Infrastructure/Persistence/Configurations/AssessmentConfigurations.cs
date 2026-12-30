namespace TotsToTops.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TotsToTops.Domain.Entities;

public sealed class QuestionSetConfiguration : IEntityTypeConfiguration<QuestionSet>
{
    public void Configure(EntityTypeBuilder<QuestionSet> b)
    {
        Auditing.Apply(b);
        b.ToTable("QuestionSets", t => t.HasCheckConstraint("CK_QuestionSets_PassingThreshold", "[PassingThresholdPercent] BETWEEN 0 AND 100"));
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.Difficulty).HasConversion<int>().IsRequired();
        b.Property(x => x.Type).HasConversion<int>().IsRequired();
        b.Property(x => x.SurveyJsSchemaJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.AllowsFileUpload).HasDefaultValue(false);
        b.HasIndex(x => new { x.SubjectId, x.Type, x.Difficulty });
        b.HasOne(x => x.Subject).WithMany(x => x.QuestionSets).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuestionSetAssignmentConfiguration : IEntityTypeConfiguration<QuestionSetAssignment>
{
    public void Configure(EntityTypeBuilder<QuestionSetAssignment> b)
    {
        Auditing.Apply(b);
        b.ToTable("QuestionSetAssignments");
        b.Property(x => x.AssignedAt).IsRequired();
        b.HasIndex(x => new { x.QuestionSetId, x.StudentId }).IsUnique();
        b.HasIndex(x => x.StudentId);
        b.HasOne(x => x.QuestionSet)
            .WithMany(x => x.Assignments)
            .HasForeignKey(x => x.QuestionSetId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Student)
            .WithMany(x => x.Assignments)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> b)
    {
        Auditing.Apply(b);
        b.ToTable("Questions");
        b.Property(x => x.PromptText).HasMaxLength(2000).IsRequired();
        b.Property(x => x.ImageUrl).HasMaxLength(1000);
        b.Property(x => x.AudioUrl).HasMaxLength(1000);
        b.Property(x => x.SurveyJsQuestionJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.HintText).HasMaxLength(1000);
        b.Property(x => x.ExplanationText).HasMaxLength(2000);
        b.Property(x => x.OptionsJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.CorrectAnswerJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Difficulty).HasConversion<int>().IsRequired();
        b.Property(x => x.Type).HasConversion<int>().HasDefaultValue(TotsToTops.Domain.Enums.QuestionType.MultipleChoice).IsRequired();
        b.HasIndex(x => new { x.QuestionSetId, x.DisplayOrder });
        b.HasIndex(x => x.SkillTagId);
        b.HasOne(x => x.QuestionSet).WithMany(x => x.Questions).HasForeignKey(x => x.QuestionSetId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.SkillTag).WithMany(x => x.Questions).HasForeignKey(x => x.SkillTagId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkflowGraphConfiguration : IEntityTypeConfiguration<WorkflowGraph>
{
    public void Configure(EntityTypeBuilder<WorkflowGraph> b)
    {
        Auditing.Apply(b);
        b.ToTable("WorkflowGraphs");
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.NodesJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.EdgesJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.Version).IsRequired();
        b.HasIndex(x => new { x.BoardId, x.ClassLevelId, x.SubjectId });
        b.HasOne(x => x.Board).WithMany(x => x.WorkflowGraphs).HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ClassLevel).WithMany(x => x.WorkflowGraphs).HasForeignKey(x => x.ClassLevelId).OnDelete(DeleteBehavior.Restrict);
        // Subject already cascades from Board/Class deletes are restricted, so keep Restrict here to avoid multiple cascade paths.
        b.HasOne(x => x.Subject).WithMany(x => x.WorkflowGraphs).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
    }
}
