using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class QuestionModelConfiguration : IEntityTypeConfiguration<QuestionModel>
{
    public void Configure(EntityTypeBuilder<QuestionModel> builder)
    {
        builder.ToTable("QuestionModels");
        builder.HasKey(qm => qm.Id);
        builder.Property(qm => qm.Id).ValueGeneratedOnAdd();
        builder.Property(qm => qm.SubjectId).IsRequired();
        builder.Property(qm => qm.ModelName).IsRequired().HasMaxLength(200);
        builder.Property(qm => qm.Description).HasMaxLength(1000);
        builder.Property(qm => qm.TotalOccurrences).IsRequired();
        builder.Property(qm => qm.FirstYearSeen).IsRequired();
        builder.Property(qm => qm.LastYearSeen).IsRequired();
        builder.Property(qm => qm.AvgYearsBetween).IsRequired();
        builder.Property(qm => qm.DifficultyProfile).HasMaxLength(1000);
        builder.Property(qm => qm.CreatedAt).IsRequired();

        builder.HasOne(qm => qm.Subject)
            .WithMany()
            .HasForeignKey(qm => qm.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(qm => qm.Instances)
            .WithOne(qmi => qmi.Model)
            .HasForeignKey(qmi => qmi.QuestionModelId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(qm => qm.SubjectId);
    }
}
