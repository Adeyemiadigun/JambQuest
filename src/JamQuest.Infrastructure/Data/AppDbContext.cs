using JamQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace JamQuest.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserStreak> UserStreaks => Set<UserStreak>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();
    public DbSet<AttemptQuestion> AttemptQuestions => Set<AttemptQuestion>();
    public DbSet<TopicMastery> TopicMasteries => Set<TopicMastery>();
    public DbSet<StudyNote> StudyNotes => Set<StudyNote>();
    public DbSet<QuestionReport> QuestionReports => Set<QuestionReport>();
    public DbSet<TopicTrend> TopicTrends => Set<TopicTrend>();
    public DbSet<QuestionModel> QuestionModels => Set<QuestionModel>();
    public DbSet<QuestionModelInstance> QuestionModelInstances => Set<QuestionModelInstance>();
    public DbSet<StudentTopicInsight> StudentTopicInsights => Set<StudentTopicInsight>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<MistakeBankEntry> MistakeBankEntries => Set<MistakeBankEntry>();
    public DbSet<UtmeMockSummary> UtmeMockSummaries => Set<UtmeMockSummary>();
    public DbSet<TopicPrerequisite> TopicPrerequisites => Set<TopicPrerequisite>();
    public DbSet<AttemptAnswerErrorTag> AttemptAnswerErrorTags => Set<AttemptAnswerErrorTag>();
    public DbSet<QuestionModelJob> QuestionModelJobs => Set<QuestionModelJob>();
    public DbSet<StudentStudyNote> StudentStudyNotes => Set<StudentStudyNote>();
    public DbSet<StudyNoteGenerationJob> StudyNoteGenerationJobs => Set<StudyNoteGenerationJob>();
    public DbSet<StudentSavedStudyNote> StudentSavedStudyNotes => Set<StudentSavedStudyNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<UserStreak>().HasIndex(s => s.UserId).IsUnique();
        modelBuilder.Entity<TopicMastery>().HasIndex(m => new { m.UserId, m.TopicId }).IsUnique();
        modelBuilder.Entity<Attempt>().HasIndex(a => a.UserId);
        modelBuilder.Entity<Attempt>().HasIndex(a => a.TopicId);
        modelBuilder.Entity<AttemptAnswer>().HasIndex(a => a.QuestionId);
        modelBuilder.Entity<QuestionOption>()
            .HasIndex(qo => new { qo.QuestionId, qo.OptionLetter }).IsUnique();
        modelBuilder.Entity<Topic>()
            .HasIndex(t => new { t.SubjectId, t.OrderIndex }).IsUnique();
        modelBuilder.Entity<Subject>()
            .HasIndex(s => s.Code).IsUnique();
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.TokenHash).IsUnique();

        // Enforce UTC across every DateTime and DateTime? property in the model.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc
                ? v
                : v.Kind == DateTimeKind.Local
                    ? v.ToUniversalTime()
                    : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue
                ? (v.Value.Kind == DateTimeKind.Utc
                    ? v.Value
                    : v.Value.Kind == DateTimeKind.Local
                        ? v.Value.ToUniversalTime()
                        : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc))
                : null,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                    property.SetValueConverter(utcConverter);
                else if (property.ClrType == typeof(DateTime?))
                    property.SetValueConverter(nullableUtcConverter);
            }
        }
    }
}
