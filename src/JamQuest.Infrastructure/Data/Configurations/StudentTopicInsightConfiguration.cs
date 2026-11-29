using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class StudentTopicInsightConfiguration : IEntityTypeConfiguration<StudentTopicInsight>
{
    public void Configure(EntityTypeBuilder<StudentTopicInsight> builder)
    {
        builder.ToTable("StudentTopicInsights");
        builder.HasKey(sti => sti.Id);
        builder.Property(sti => sti.Id).ValueGeneratedOnAdd();
        builder.Property(sti => sti.MasteryScore).IsRequired();
        builder.Property(sti => sti.TopicRecurrenceRate).IsRequired();
        builder.Property(sti => sti.YearsSinceLastAppearance).IsRequired();
        builder.Property(sti => sti.PredictedLikelihoodNextExam).IsRequired();
        builder.Property(sti => sti.RecommendedFocus).HasMaxLength(500);
        builder.Property(sti => sti.UpdatedAt).IsRequired();

        builder.HasIndex(sti => new { sti.UserId, sti.SubtopicId }).IsUnique();
    }
}
