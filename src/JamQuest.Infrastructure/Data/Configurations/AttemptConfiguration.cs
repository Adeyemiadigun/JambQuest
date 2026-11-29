using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class AttemptConfiguration : IEntityTypeConfiguration<Attempt>
{
    public void Configure(EntityTypeBuilder<Attempt> builder)
    {
        builder.ToTable("Attempts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();
        builder.Property(a => a.Score).IsRequired();
        builder.Property(a => a.TotalQuestions).IsRequired();
        builder.Property(a => a.TimeLimitMinutes).IsRequired();
        builder.Property(a => a.TimeSpentSeconds).IsRequired();
        builder.Property(a => a.StartedAt).IsRequired();
        builder.Property(a => a.CompletedAt);

        builder.HasMany(a => a.Answers)
            .WithOne(aa => aa.Attempt)
            .HasForeignKey(aa => aa.AttemptId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
