using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class AttemptConfiguration : IEntityTypeConfiguration<Attempt>
{
    public void Configure(EntityTypeBuilder<Attempt> builder)
    {
        builder.ToTable("Attempts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();
        builder.Property(a => a.Score).IsRequired();
        builder.Property(a => a.TotalQuestions).IsRequired();
        builder.Property(a => a.TimeLimitMinutes).IsRequired();
        builder.Property(a => a.TimeSpentSeconds).IsRequired();
        builder.Property(a => a.StartedAt).IsRequired();
        builder.Property(a => a.CompletedAt);
        builder.Property(a => a.AttemptType).IsRequired().HasMaxLength(20).HasDefaultValue("normal");
        builder.Property(a => a.SourceAttemptId);

        builder.HasOne(a => a.SourceAttempt)
            .WithMany()
            .HasForeignKey(a => a.SourceAttemptId)
            .OnDelete(DeleteBehavior.Restrict);
        // PostgreSQL system column optimistic concurrency token to prevent double-submit races.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasOne(a => a.Subject)
            .WithMany()
            .HasForeignKey(a => a.SubjectId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Topic)
            .WithMany()
            .HasForeignKey(a => a.TopicId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(a => a.Answers)
            .WithOne(aa => aa.Attempt)
            .HasForeignKey(aa => aa.AttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.UserId, a.CompletedAt, a.StartedAt });
    }
}
