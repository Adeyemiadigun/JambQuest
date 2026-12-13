using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class StudentSavedStudyNoteConfiguration : IEntityTypeConfiguration<StudentSavedStudyNote>
{
    public void Configure(EntityTypeBuilder<StudentSavedStudyNote> builder)
    {
        builder.ToTable("StudentSavedStudyNotes");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();
        builder.Property(s => s.UserId).IsRequired();
        builder.Property(s => s.TopicId).IsRequired();
        builder.Property(s => s.CreatedAtUtc).IsRequired();

        builder.HasIndex(s => new { s.UserId, s.TopicId }).IsUnique();
        builder.HasIndex(s => new { s.UserId, s.CreatedAtUtc }).IsDescending(false, true);
    }
}
