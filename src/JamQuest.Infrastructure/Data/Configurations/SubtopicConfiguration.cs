using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class SubtopicConfiguration : IEntityTypeConfiguration<Subtopic>
{
    public void Configure(EntityTypeBuilder<Subtopic> builder)
    {
        builder.ToTable("Subtopics");
        builder.HasKey(st => st.Id);
        builder.Property(st => st.Id).ValueGeneratedOnAdd();
        builder.Property(st => st.Name).IsRequired().HasMaxLength(200);
        builder.Property(st => st.OrderIndex).IsRequired();
        builder.Property(st => st.CreatedAt).IsRequired();

        builder.HasMany(st => st.Questions)
            .WithOne(q => q.Subtopic)
            .HasForeignKey(q => q.SubtopicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(st => st.Masteries)
            .WithOne(m => m.Subtopic)
            .HasForeignKey(m => m.SubtopicId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
