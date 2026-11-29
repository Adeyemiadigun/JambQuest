using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class AttemptAnswerConfiguration : IEntityTypeConfiguration<AttemptAnswer>
{
    public void Configure(EntityTypeBuilder<AttemptAnswer> builder)
    {
        builder.ToTable("AttemptAnswers");
        builder.HasKey(aa => aa.Id);
        builder.Property(aa => aa.Id).ValueGeneratedOnAdd();
        builder.Property(aa => aa.SelectedOptionId);
        builder.Property(aa => aa.IsCorrect).IsRequired();
        builder.Property(aa => aa.TimeTakenSeconds).IsRequired();

        builder.HasOne(aa => aa.SelectedOption)
            .WithMany()
            .HasForeignKey(aa => aa.SelectedOptionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(aa => new { aa.AttemptId, aa.QuestionId }).IsUnique();
    }
}
