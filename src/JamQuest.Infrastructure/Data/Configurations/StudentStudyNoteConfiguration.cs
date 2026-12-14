using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class StudentStudyNoteConfiguration : IEntityTypeConfiguration<StudentStudyNote>
{
    public void Configure(EntityTypeBuilder<StudentStudyNote> builder)
    {
        builder.ToTable("StudentStudyNotes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedOnAdd();
        builder.Property(n => n.Title).IsRequired().HasMaxLength(200);
        builder.Property(n => n.Content).IsRequired().HasMaxLength(10000);
        builder.Property(n => n.KeyConcepts).HasMaxLength(4000);
        builder.Property(n => n.KeyFormulas).HasMaxLength(2000);
        builder.Property(n => n.WorkedExample).HasMaxLength(4000);
        builder.Property(n => n.VideoUrl).HasMaxLength(500);
        builder.Property(n => n.SuggestedVideosJson).HasMaxLength(4000);
        builder.Property(n => n.SuggestedSearchQuery).HasMaxLength(200);
        builder.Property(n => n.RequestFocus).HasMaxLength(500);
        builder.Property(n => n.Status).IsRequired().HasMaxLength(20);
        builder.Property(n => n.AiGrade);
        builder.Property(n => n.AiGradeBreakdownJson).HasMaxLength(2000);
        builder.Property(n => n.PromptVersion).HasMaxLength(50);
        builder.Property(n => n.GeneratorModel).HasMaxLength(100);
        builder.Property(n => n.VerifierModel).HasMaxLength(100);
        builder.Property(n => n.ErrorMessage).HasMaxLength(2000);
        builder.Property(n => n.CreatedAtUtc).IsRequired();
        builder.Property(n => n.UpdatedAtUtc).IsRequired();
        builder.Property(n => n.CompletedAtUtc);

        builder.HasIndex(n => new { n.UserId, n.TopicId });
        builder.HasIndex(n => new { n.UserId, n.CreatedAtUtc }).IsDescending(false, true);
    }
}
