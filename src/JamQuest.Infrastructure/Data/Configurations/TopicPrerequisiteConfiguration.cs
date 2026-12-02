using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class TopicPrerequisiteConfiguration : IEntityTypeConfiguration<TopicPrerequisite>
{
    public void Configure(EntityTypeBuilder<TopicPrerequisite> builder)
    {
        builder.ToTable("TopicPrerequisites");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Property(p => p.Strength).IsRequired();
        builder.HasIndex(p => new { p.TopicId, p.PrerequisiteTopicId }).IsUnique();

        builder.HasOne(p => p.Topic)
            .WithMany()
            .HasForeignKey(p => p.TopicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.PrerequisiteTopic)
            .WithMany()
            .HasForeignKey(p => p.PrerequisiteTopicId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
