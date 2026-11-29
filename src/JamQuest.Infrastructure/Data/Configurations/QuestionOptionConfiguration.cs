using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class QuestionOptionConfiguration : IEntityTypeConfiguration<QuestionOption>
{
    public void Configure(EntityTypeBuilder<QuestionOption> builder)
    {
        builder.ToTable("QuestionOptions");
        builder.HasKey(qo => qo.Id);
        builder.Property(qo => qo.Id).ValueGeneratedOnAdd();
        builder.Property(qo => qo.OptionLetter).IsRequired().HasMaxLength(2);
        builder.Property(qo => qo.OptionText).IsRequired().HasMaxLength(500);
        builder.Property(qo => qo.IsCorrect).IsRequired();
    }
}
