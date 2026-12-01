using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class QuestionModelInstanceConfiguration : IEntityTypeConfiguration<QuestionModelInstance>
{
    public void Configure(EntityTypeBuilder<QuestionModelInstance> builder)
    {
        builder.ToTable("QuestionModelInstances");
        builder.HasKey(qmi => qmi.Id);
        builder.Property(qmi => qmi.Id).ValueGeneratedOnAdd();
        builder.Property(qmi => qmi.ExamYear).IsRequired();
        builder.Property(qmi => qmi.VariationType).IsRequired().HasMaxLength(20);

        builder.HasOne(qmi => qmi.Question)
            .WithMany(q => q.ModelInstances)
            .HasForeignKey(qmi => qmi.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(qmi => new { qmi.QuestionModelId, qmi.QuestionId }).IsUnique();
    }
}
