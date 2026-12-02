using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class AttemptRepository : Repository<Attempt>, IAttemptRepository
{
    public AttemptRepository(AppDbContext db) : base(db) { }

    public override Task<Attempt?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Db.Attempts
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Options)
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Topic)
            .Include(a => a.Topic)
            .Include(a => a.SelectedQuestions)
                .ThenInclude(aq => aq.Question)
                    .ThenInclude(q => q.Topic)
                        .ThenInclude(t => t.Subject)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<int?> GetOwnerIdAsync(int id, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => (int?)a.UserId)
            .FirstOrDefaultAsync(ct);

    public Task<Attempt?> GetByIdReadOnlyAsync(int id, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Options)
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Topic)
            .Include(a => a.Topic)
            .Include(a => a.SelectedQuestions)
                .ThenInclude(aq => aq.Question)
                    .ThenInclude(q => q.Topic)
                        .ThenInclude(t => t.Subject)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<List<Attempt>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue && a.AttemptType != "utme_mock")
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);

    public async Task<(int TotalAttempts, double AverageScore)> GetUserDashboardStatsAsync(
        int userId,
        CancellationToken ct = default)
    {
        var summary = await Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue && a.TotalQuestions > 0 && a.AttemptType != "utme_mock")
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalAttempts = g.Count(),
                AverageScore = g.Average(a => (double)a.Score / a.TotalQuestions * 100.0)
            })
            .FirstOrDefaultAsync(ct);

        return summary is null
            ? (0, 0)
            : (summary.TotalAttempts, Math.Round(summary.AverageScore, 1));
    }

    public async Task<PagedResult<QuestionDto>> GetAssignedQuestionsAsync(int attemptId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = Db.AttemptQuestions
            .AsNoTracking()
            .Where(aq => aq.AttemptId == attemptId)
            .Include(aq => aq.Question)
            .ThenInclude(q => q.Options)
            .OrderBy(aq => aq.OrderIndex)
            .Select(aq => aq.Question);

        var total = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(q => new QuestionDto(
                q.Id,
                q.QuestionText,
                null,
                q.ImageUrl,
                q.Difficulty,
                q.Year,
                q.ExamReference,
                q.HasDiagram,
                q.DiagramDescription,
                q.Options.OrderBy(o => o.OptionLetter)
                    .Select(o => new QuestionOptionDto(o.Id, o.OptionLetter, o.OptionText))
                    .ToList()))
            .ToListAsync(ct);

        return new PagedResult<QuestionDto>(items, page, pageSize, total, totalPages);
    }

    public async Task<MetricsDto> GetStudentMetricsAsync(int userId, int? subjectId, int? topicId, CancellationToken ct = default)
    {
        var subjectMetrics = await Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue && a.AttemptType != "utme_mock" && a.SubjectId.HasValue)
            .GroupBy(a => new { a.SubjectId, a.Subject!.Name })
            .Select(g => new SubjectMetricDto(
                g.Key.SubjectId,
                g.Key.Name,
                g.Count(),
                g.Average(a => (double)a.Score / a.TotalQuestions * 100)))
            .ToListAsync(ct);

        var answersQuery = Db.AttemptAnswers
            .AsNoTracking()
            .Where(a => a.Attempt.UserId == userId
                && a.Attempt.CompletedAt.HasValue
                && a.Attempt.AttemptType != "utme_mock"
                && a.SelectedOptionId.HasValue);

        if (subjectId.HasValue)
            answersQuery = answersQuery.Where(a => a.Attempt.SubjectId == subjectId.Value);
        if (topicId.HasValue)
            answersQuery = answersQuery.Where(a => a.Question.TopicId == topicId.Value);

        var topicAggregates = await answersQuery
            .GroupBy(a => new { a.Question.TopicId, a.Question.Topic.Name })
            .Select(g => new
            {
                g.Key.TopicId,
                TopicName = g.Key.Name,
                AttemptCount = g.Select(x => x.AttemptId).Distinct().Count(),
                DistinctQuestions = g.Select(x => x.QuestionId).Distinct().Count(),
                TotalAnswered = g.Count(),
                CorrectCount = g.Count(x => x.IsCorrect)
            })
            .ToListAsync(ct);

        var topicMetrics = topicAggregates
            .Select(g => new TopicMetricDto(
                g.TopicId,
                g.TopicName,
                g.AttemptCount,
                g.DistinctQuestions,
                g.CorrectCount,
                g.TotalAnswered == 0 ? 0 : Math.Round(g.CorrectCount * 100.0 / g.TotalAnswered, 1),
                0,
                false))
            .ToList();

        var attemptStats = await Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue && a.AttemptType != "utme_mock")
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Average = g.Where(a => a.TotalQuestions > 0).Average(a => (double?)a.Score / a.TotalQuestions * 100) ?? 0
            })
            .FirstOrDefaultAsync(ct);

        var completedCount = attemptStats?.Count ?? 0;
        var average = attemptStats?.Average ?? 0;

        var mastery = await Db.TopicMasteries.AsNoTracking()
            .Include(m => m.Topic)
            .Where(m => m.UserId == userId)
            .ToListAsync(ct);
        var masteryByTopic = mastery.ToDictionary(m => m.TopicId);

        topicMetrics = topicMetrics
            .Select(item => masteryByTopic.TryGetValue(item.TopicId, out var existing)
                ? item with { BestScore = existing.BestScore, Mastered = existing.IsMastered }
                : item)
            .ToList();

        var weak = topicMetrics.Where(t => t.Accuracy < 60).Select(t => t.TopicName).Distinct().ToList();
        var streak = await Db.UserStreaks.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var topStudyActions = await BuildTopStudyActionsAsync(userId, mastery, topicMetrics, ct);
        var questionTypeMetrics = await BuildQuestionTypeMetricsAsync(userId, subjectId, topicId, ct);

        return new MetricsDto(
            streak?.GetEffectiveCurrentStreak(today) ?? 0,
            streak?.LongestStreak ?? 0,
            completedCount,
            Math.Round(average, 1),
            subjectMetrics,
            topicMetrics,
            weak,
            topStudyActions,
            questionTypeMetrics);
    }

    private async Task<List<TopStudyActionDto>> BuildTopStudyActionsAsync(
        int userId,
        IReadOnlyCollection<TopicMastery> mastery,
        IReadOnlyCollection<TopicMetricDto> topicMetrics,
        CancellationToken ct)
    {
        var insights = await Db.StudentTopicInsights
            .AsNoTracking()
            .Include(i => i.Topic)
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);

        var combined = topicMetrics
            .Select(metric =>
            {
                var existingMastery = mastery.SingleOrDefault(m => m.TopicId == metric.TopicId);
                var insight = insights.SingleOrDefault(i => i.TopicId == metric.TopicId);
                var masteryScore = existingMastery?.BestScore ?? metric.Accuracy;
                var recurrence = insight?.TopicRecurrenceRate
                    ?? (metric.Accuracy > 0 ? metric.Accuracy / 100.0 : 0.5);
                var yearsSince = insight?.YearsSinceLastAppearance ?? 0;
                var overdueWeight = 1.0 + (Math.Min(yearsSince, 5) * 0.1);
                var priority = Math.Round((100 - masteryScore) * recurrence * overdueWeight, 1);
                var advice = masteryScore < 60
                    ? $"Focus on {metric.TopicName}: {masteryScore:0}% mastery and recurring JAMB coverage."
                    : $"Review {metric.TopicName}: {masteryScore:0}% mastery—use timed mixed-question drills.";

                return new
                {
                    metric.TopicId,
                    metric.TopicName,
                    MasteryScore = (int)Math.Round(masteryScore),
                    recurrence,
                    YearsSince = yearsSince,
                    Priority = priority,
                    Advice = advice
                };
            })
            .OrderByDescending(x => x.Priority)
            .Take(3)
            .ToList();

        return combined
            .Select((item, index) => new TopStudyActionDto(
                index + 1,
                item.TopicId,
                item.TopicName,
                item.MasteryScore,
                item.recurrence,
                item.YearsSince,
                item.Priority,
                item.Advice))
            .ToList();
    }

    private async Task<List<QuestionSkillMetricDto>> BuildQuestionTypeMetricsAsync(
        int userId,
        int? subjectId,
        int? topicId,
        CancellationToken ct)
    {
        var baseQuery = Db.AttemptAnswers
            .AsNoTracking()
            .Where(a => a.Attempt.UserId == userId
                && a.Attempt.CompletedAt.HasValue
                && a.Attempt.AttemptType != "utme_mock"
                && a.SelectedOptionId.HasValue);

        if (subjectId.HasValue)
            baseQuery = baseQuery.Where(a => a.Question.Topic.SubjectId == subjectId.Value);
        if (topicId.HasValue)
            baseQuery = baseQuery.Where(a => a.Question.TopicId == topicId.Value);

        var stats = await baseQuery
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TheoryTotal = g.Count(a => !a.Question.HasDiagram
                    && a.Question.ModelInstances.Any(mi => mi.VariationType == "exact" || mi.VariationType == "reworded")),
                TheoryCorrect = g.Count(a => a.IsCorrect && !a.Question.HasDiagram
                    && a.Question.ModelInstances.Any(mi => mi.VariationType == "exact" || mi.VariationType == "reworded")),
                CalcTotal = g.Count(a => a.Question.ModelInstances.Any(mi => mi.VariationType == "numbers")),
                CalcCorrect = g.Count(a => a.IsCorrect && a.Question.ModelInstances.Any(mi => mi.VariationType == "numbers")),
                DiagramTotal = g.Count(a => a.Question.HasDiagram),
                DiagramCorrect = g.Count(a => a.IsCorrect && a.Question.HasDiagram)
            })
            .FirstOrDefaultAsync(ct);

        if (stats is null)
            return [];

        var buckets = new (string Skill, int Total, int Correct)[]
        {
            ("Theory / Definitions", stats.TheoryTotal, stats.TheoryCorrect),
            ("Calculations / Numbers", stats.CalcTotal, stats.CalcCorrect),
            ("Diagram Reading", stats.DiagramTotal, stats.DiagramCorrect)
        };

        var result = new List<QuestionSkillMetricDto>();
        foreach (var (skill, total, correct) in buckets)
        {
            if (total == 0)
                continue;

            var accuracy = Math.Round(correct * 100.0 / total, 1);
            var action = accuracy < 60
                ? skill == "Diagram Reading"
                    ? "Practise graph interpretation and label/axis reading."
                    : skill == "Calculations / Numbers"
                        ? "Practise timed calculations and unit-checking."
                        : "Review definitions and use active recall."
                : $"Maintain {skill.ToLowerInvariant()} performance with mixed practice.";

            result.Add(new QuestionSkillMetricDto(skill, total, correct, accuracy, action));
        }

        return result;
    }

    public async Task<PagedResult<AttemptHistoryItemDto>> GetHistoryAsync(int userId, int? subjectId, int? topicId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = Db.Attempts
            .AsNoTracking()
            .Include(a => a.Subject)
            .Include(a => a.Topic)
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue && a.AttemptType != "utme_mock");

        if (subjectId.HasValue)
            query = query.Where(a => a.SubjectId == subjectId.Value);

        if (topicId.HasValue)
        {
            query = query.Where(a => a.TopicId == topicId.Value
                || (a.TopicId == null && a.SelectedQuestions.Any(aq => aq.Question.TopicId == topicId.Value)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.StartedAt)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AttemptHistoryItemDto(
                a.Id,
                a.SubjectId!.Value,
                a.Subject!.Name,
                a.TopicId,
                a.Topic != null ? a.Topic.Name : null,
                a.TopicId.HasValue ? "topic" : "subject",
                a.Score,
                a.TotalQuestions,
                a.Percentage,
                a.StartedAt,
                a.CompletedAt,
                a.TimeSpentSeconds))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResult<AttemptHistoryItemDto>(items, page, pageSize, total, totalPages);
    }

    public Task<List<Attempt>> GetByUserAndTopicAsync(int userId, int topicId, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.TopicId == topicId && a.CompletedAt.HasValue)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);
}
