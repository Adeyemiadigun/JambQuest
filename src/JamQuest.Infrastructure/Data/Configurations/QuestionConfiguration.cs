using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("Questions");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).ValueGeneratedOnAdd();
        builder.Property(q => q.QuestionText).IsRequired().HasMaxLength(2000);
        builder.Property(q => q.Explanation).HasMaxLength(4000);
        builder.Property(q => q.ImageUrl).HasMaxLength(500);
        builder.Property(q => q.Difficulty).IsRequired().HasMaxLength(20);
        builder.Property(q => q.Year);
        builder.Property(q => q.Source).HasMaxLength(100);
        builder.Property(q => q.ExamReference).IsRequired().HasMaxLength(50);
        builder.Property(q => q.HasDiagram).IsRequired();
        builder.Property(q => q.DiagramDescription).HasMaxLength(500);
        builder.Property(q => q.CreatedAt).IsRequired();

        builder.Navigation(q => q.Options)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(q => q.Options)
            .WithOne(o => o.Question)
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(q => q.AttemptAnswers)
            .WithOne(aa => aa.Question)
            .HasForeignKey(aa => aa.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(q => q.Reports)
            .WithOne(r => r.Question)
            .HasForeignKey(r => r.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(q => new { q.SubtopicId, q.Year });
    }
}
