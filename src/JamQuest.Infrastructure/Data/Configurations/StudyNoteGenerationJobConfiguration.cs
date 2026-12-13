using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class StudyNoteGenerationJobConfiguration : IEntityTypeConfiguration<StudyNoteGenerationJob>
{
    public void Configure(EntityTypeBuilder<StudyNoteGenerationJob> builder)
    {
        builder.ToTable("StudyNoteGenerationJobs");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Kind).IsRequired().HasMaxLength(20);
        builder.Property(j => j.TopicId).IsRequired();
        builder.Property(j => j.StudentStudyNoteId);
        builder.Property(j => j.RequestedByUserId).IsRequired();
        builder.Property(j => j.Status).IsRequired().HasMaxLength(20);
        builder.Property(j => j.AttemptCount).IsRequired();
        builder.Property(j => j.FinalScore);
        builder.Property(j => j.Error).HasMaxLength(2000);
        builder.Property(j => j.EnqueuedAtUtc).IsRequired();

        // Worker polling (mirror QuestionModelJobConfiguration), active-job lookups
        // per topic/kind, and per-user daily-cap counts by enqueue time.
        builder.HasIndex(j => new { j.Status, j.EnqueuedAtUtc });
        builder.HasIndex(j => new { j.TopicId, j.Kind, j.Status });
        builder.HasIndex(j => new { j.RequestedByUserId, j.EnqueuedAtUtc });
    }
}
