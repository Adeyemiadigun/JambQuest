using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public sealed class AttemptAnswerErrorTagConfiguration : IEntityTypeConfiguration<AttemptAnswerErrorTag>
{
    public void Configure(EntityTypeBuilder<AttemptAnswerErrorTag> builder)
    {
        builder.ToTable("AttemptAnswerErrorTags");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedOnAdd();
        builder.Property(t => t.Category).IsRequired().HasMaxLength(40);
        builder.Property(t => t.TaggedAt).IsRequired();
        builder.HasIndex(t => new { t.AttemptAnswerId, t.UserId }).IsUnique();

        builder.HasOne(t => t.AttemptAnswer)
            .WithMany()
            .HasForeignKey(t => t.AttemptAnswerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
