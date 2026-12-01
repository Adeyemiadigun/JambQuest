using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class TopicTrendConfiguration : IEntityTypeConfiguration<TopicTrend>
{
    public void Configure(EntityTypeBuilder<TopicTrend> builder)
    {
        builder.ToTable("TopicTrends");
        builder.HasKey(tt => tt.Id);
        builder.Property(tt => tt.Id).ValueGeneratedOnAdd();
        builder.Property(tt => tt.ExamYear).IsRequired();
        builder.Property(tt => tt.QuestionCount).IsRequired();
        builder.Property(tt => tt.RecurrenceRate).IsRequired();
        builder.Property(tt => tt.ComputedAt).IsRequired();

        builder.HasIndex(tt => new { tt.SubjectId, tt.TopicId, tt.SubtopicId, tt.ExamYear })
            .IsUnique()
            .AreNullsDistinct(false);
    }
}
