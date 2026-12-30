namespace TotsToTops.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TotsToTops.Domain.Entities;
using TotsToTops.Domain.Enums;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        Auditing.Apply(b);
        b.ToTable("Students");

        b.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Username).HasMaxLength(80).IsRequired();
        b.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        b.Property(x => x.MustChangePassword).HasDefaultValue(true);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.OnboardingCompleted).HasDefaultValue(false);
        b.Property(x => x.PhoneNumber).HasMaxLength(30);
        b.Property(x => x.Gender).HasConversion<int>().HasDefaultValue(Gender.Unspecified);
        b.Property(x => x.ParentName).HasMaxLength(150);
        b.Property(x => x.Address).HasMaxLength(300);
        b.Property(x => x.CredentialsDeliveryStatus).HasMaxLength(200);

        b.HasIndex(x => x.Email).IsUnique();
        b.HasIndex(x => x.Username).IsUnique();
        b.HasIndex(x => x.BoardId);
        b.HasIndex(x => x.ClassLevelId);

        b.HasOne(x => x.Board)
            .WithMany()
            .HasForeignKey(x => x.BoardId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.ClassLevel)
            .WithMany()
            .HasForeignKey(x => x.ClassLevelId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
