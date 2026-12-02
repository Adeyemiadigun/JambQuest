using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class QuestionModelJobConfiguration : IEntityTypeConfiguration<QuestionModelJob>
{
    public void Configure(EntityTypeBuilder<QuestionModelJob> builder)
    {
        builder.ToTable("QuestionModelJobs");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.SubjectId).IsRequired();
        builder.Property(j => j.SimilarityThreshold).IsRequired();
        builder.Property(j => j.Status).IsRequired().HasMaxLength(32);
        builder.Property(j => j.Error).HasMaxLength(2000);
        builder.Property(j => j.EnqueuedAtUtc).IsRequired();

        builder.HasIndex(j => new { j.Status, j.EnqueuedAtUtc });
    }
}
