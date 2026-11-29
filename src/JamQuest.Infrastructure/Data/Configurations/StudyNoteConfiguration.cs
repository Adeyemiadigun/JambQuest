using JamQuest.Domain.Entities;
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
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();

        builder.HasIndex(s => s.SubtopicId).IsUnique();
    }
}
