using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class UtmeMockSummaryConfiguration : IEntityTypeConfiguration<UtmeMockSummary>
{
    public void Configure(EntityTypeBuilder<UtmeMockSummary> builder)
    {
        builder.ToTable("UtmeMockSummaries");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();
        builder.Property(s => s.SubjectBreakdownJson).IsRequired();
        builder.Property(s => s.CutoffStatus).IsRequired().HasMaxLength(20);
        builder.Property(s => s.FatigueLevel).IsRequired().HasMaxLength(20);
        builder.HasIndex(s => new { s.UserId, s.CompletedAt });
        builder.HasIndex(s => s.AttemptId).IsUnique();

        builder.HasOne(s => s.Attempt)
            .WithMany()
            .HasForeignKey(s => s.AttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
