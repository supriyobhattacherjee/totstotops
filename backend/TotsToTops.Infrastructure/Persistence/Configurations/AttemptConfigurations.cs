namespace TotsToTops.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TotsToTops.Domain.Entities;

public sealed class StudentAttemptConfiguration : IEntityTypeConfiguration<StudentAttempt>
{
    public void Configure(EntityTypeBuilder<StudentAttempt> b)
    {
        Auditing.Apply(b);
        b.ToTable("StudentAttempts", t => t.HasCheckConstraint("CK_StudentAttempts_Score", "[ScorePercent] IS NULL OR ([ScorePercent] BETWEEN 0 AND 100)"));
        b.Property(x => x.StudentDisplayName).HasMaxLength(150);
        b.Property(x => x.ScorePercent).HasPrecision(5, 2);
        b.Property(x => x.RequiresManualReview).HasDefaultValue(false);
        b.Property(x => x.PendingReviewCount).HasDefaultValue(0);
        b.HasIndex(x => new { x.StudentId, x.StartedAt });
        b.HasIndex(x => x.QuestionSetId);
        b.HasOne(x => x.QuestionSet).WithMany(x => x.Attempts).HasForeignKey(x => x.QuestionSetId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StudentAnswerConfiguration : IEntityTypeConfiguration<StudentAnswer>
{
    public void Configure(EntityTypeBuilder<StudentAnswer> b)
    {
        Auditing.Apply(b);
        b.ToTable("StudentAnswers");
        b.Property(x => x.SelectedAnswer).HasColumnType("nvarchar(max)");
        b.Property(x => x.RequiresManualReview).HasDefaultValue(false);
        b.Property(x => x.Flag).HasConversion<int>().IsRequired();
        b.HasIndex(x => new { x.StudentAttemptId, x.QuestionId }).IsUnique();
        b.HasIndex(x => x.QuestionId);
        b.HasOne(x => x.StudentAttempt).WithMany(x => x.Answers).HasForeignKey(x => x.StudentAttemptId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Question).WithMany(x => x.Answers).HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttemptAttachmentConfiguration : IEntityTypeConfiguration<AttemptAttachment>
{
    public void Configure(EntityTypeBuilder<AttemptAttachment> b)
    {
        Auditing.Apply(b);
        b.ToTable("AttemptAttachments");
        b.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
        b.Property(x => x.StoredFileName).HasMaxLength(120).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        b.Property(x => x.StoragePath).HasMaxLength(500).IsRequired();
        b.Property(x => x.FileSizeBytes).IsRequired();
        b.HasIndex(x => x.StudentAttemptId);
        b.HasIndex(x => x.QuestionId);
        b.HasOne(x => x.StudentAttempt).WithMany(x => x.Attachments).HasForeignKey(x => x.StudentAttemptId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Question).WithMany(x => x.Attachments).HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}
