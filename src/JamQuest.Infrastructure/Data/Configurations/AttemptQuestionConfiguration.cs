using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class AttemptQuestionConfiguration : IEntityTypeConfiguration<AttemptQuestion>
{
    public void Configure(EntityTypeBuilder<AttemptQuestion> builder)
    {
        builder.ToTable("AttemptQuestions");
        builder.HasKey(x => new { x.AttemptId, x.QuestionId });
        builder.Property(x => x.OrderIndex).IsRequired();
        builder.Property(x => x.SourceRole).IsRequired().HasMaxLength(20);
        builder.Property(x => x.SourceMistakeEntryId);

        builder.HasOne(x => x.Attempt)
            .WithMany(a => a.SelectedQuestions)
            .HasForeignKey(x => x.AttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Question)
            .WithMany()
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<MistakeBankEntry>()
            .WithMany()
            .HasForeignKey(x => x.SourceMistakeEntryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.AttemptId, x.OrderIndex });
    }
}
