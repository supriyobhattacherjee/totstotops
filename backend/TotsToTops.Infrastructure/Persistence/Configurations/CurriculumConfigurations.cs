namespace TotsToTops.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TotsToTops.Domain.Entities;

internal static class Auditing
{
    public static void Apply<T>(EntityTypeBuilder<T> b) where T : Domain.Common.AuditableEntity
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.UpdatedAt);
        b.Property(x => x.Status).HasConversion<int>().IsRequired();
        b.HasIndex(x => x.Status);
    }
}

public sealed class BoardConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> b)
    {
        Auditing.Apply(b);
        b.ToTable("Boards");
        b.Property(x => x.Code).HasMaxLength(16).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class ClassLevelConfiguration : IEntityTypeConfiguration<ClassLevel>
{
    public void Configure(EntityTypeBuilder<ClassLevel> b)
    {
        Auditing.Apply(b);
        b.ToTable("ClassLevels");
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.Property(x => x.Grade).IsRequired();
        b.HasIndex(x => x.Grade).IsUnique();
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> b)
    {
        Auditing.Apply(b);
        b.ToTable("Subjects");
        b.Property(x => x.Code).HasMaxLength(32).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => new { x.BoardId, x.ClassLevelId, x.Code }).IsUnique();
        b.HasOne(x => x.Board).WithMany(x => x.Subjects).HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ClassLevel).WithMany(x => x.Subjects).HasForeignKey(x => x.ClassLevelId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SkillTagConfiguration : IEntityTypeConfiguration<SkillTag>
{
    public void Configure(EntityTypeBuilder<SkillTag> b)
    {
        Auditing.Apply(b);
        b.ToTable("SkillTags");
        b.Property(x => x.Code).HasMaxLength(100).IsRequired();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => new { x.SubjectId, x.Code }).IsUnique();
        b.HasOne(x => x.Subject).WithMany(x => x.SkillTags).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
    }
}
