using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class MistakeBankEntryConfiguration : IEntityTypeConfiguration<MistakeBankEntry>
{
    public void Configure(EntityTypeBuilder<MistakeBankEntry> builder)
    {
        builder.ToTable("MistakeBankEntries");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedOnAdd();
        builder.Property(m => m.Status).HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(m => m.ConsecutiveCorrect).IsRequired();
        builder.Property(m => m.LastCorrectUtcDate);
        builder.Property(m => m.TimesMissed).IsRequired();
        builder.Property(m => m.RelapseCount).IsRequired();
        builder.Property(m => m.FirstMissedAt).IsRequired();
        builder.Property(m => m.LastMissedAt).IsRequired();
        builder.Property(m => m.LastCorrectAt);
        builder.Property(m => m.ResolvedAt);
        builder.Property(m => m.UpdatedAt).IsRequired();

        builder.HasIndex(m => new { m.UserId, m.QuestionId }).IsUnique();
        builder.HasIndex(m => new { m.UserId, m.Status, m.LastMissedAt });
        builder.HasIndex(m => new { m.TopicId });
        builder.HasIndex(m => new { m.UserId, m.Status, m.ConsecutiveCorrect });

        builder.HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Question)
            .WithMany()
            .HasForeignKey(m => m.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Topic)
            .WithMany()
            .HasForeignKey(m => m.TopicId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
