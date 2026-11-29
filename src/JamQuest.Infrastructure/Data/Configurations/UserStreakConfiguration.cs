using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class UserStreakConfiguration : IEntityTypeConfiguration<UserStreak>
{
    public void Configure(EntityTypeBuilder<UserStreak> builder)
    {
        builder.ToTable("UserStreaks");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();
        builder.Property(s => s.CurrentStreak).IsRequired();
        builder.Property(s => s.LongestStreak).IsRequired();
        builder.Property(s => s.LastActivityDate).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();
    }
}
