using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class SubtopicMasteryConfiguration : IEntityTypeConfiguration<SubtopicMastery>
{
    public void Configure(EntityTypeBuilder<SubtopicMastery> builder)
    {
        builder.ToTable("SubtopicMasteries");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedOnAdd();
        builder.Property(m => m.BestScore).IsRequired();
        builder.Property(m => m.Attempts).IsRequired();
        builder.Property(m => m.MasteredAt);
    }
}
