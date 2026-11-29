using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamQuest.Infrastructure.Data.Configurations;

public class QuestionReportConfiguration : IEntityTypeConfiguration<QuestionReport>
{
    public void Configure(EntityTypeBuilder<QuestionReport> builder)
    {
        builder.ToTable("QuestionReports");
        builder.HasKey(qr => qr.Id);
        builder.Property(qr => qr.Id).ValueGeneratedOnAdd();
        builder.Property(qr => qr.Reason).IsRequired().HasMaxLength(100);
        builder.Property(qr => qr.Description).HasMaxLength(1000);
        builder.Property(qr => qr.Status).IsRequired().HasMaxLength(20);
        builder.Property(qr => qr.CreatedAt).IsRequired();

        builder.HasIndex(qr => qr.Status);
    }
}
