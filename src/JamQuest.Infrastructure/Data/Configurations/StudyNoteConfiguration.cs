using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class StudyNoteConfiguration : IEntityTypeConfiguration<StudyNote>
{
    public void Configure(EntityTypeBuilder<StudyNote> builder)
    {
        builder.ToTable("StudyNotes");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();
        builder.Property(s => s.Title).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Content).IsRequired().HasMaxLength(10000);
        builder.Property(s => s.KeyConcepts).HasMaxLength(4000);
        builder.Property(s => s.KeyFormulas).HasMaxLength(2000);
        builder.Property(s => s.WorkedExample).HasMaxLength(4000);
        builder.Property(s => s.VideoUrl).HasMaxLength(500);
        builder.Property(s => s.IsAiGenerated).IsRequired();
        // Default backfills existing (manual) rows as published in the migration.
        builder.Property(s => s.Status).IsRequired().HasMaxLength(20).HasDefaultValue(StudyNoteStatus.Published);
        builder.Property(s => s.AiGrade);
        builder.Property(s => s.AiGradeBreakdownJson).HasMaxLength(2000);
        builder.Property(s => s.PromptVersion).HasMaxLength(50);
        builder.Property(s => s.GeneratorModel).HasMaxLength(100);
        builder.Property(s => s.VerifierModel).HasMaxLength(100);
        builder.Property(s => s.GeneratedAtUtc);
        builder.Property(s => s.PublishedAtUtc);
        builder.Property(s => s.SuggestedSearchQuery).HasMaxLength(200);
        builder.Property(s => s.SuggestedVideosJson).HasMaxLength(4000);
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();

        builder.HasIndex(s => s.TopicId).IsUnique();
    }
}
