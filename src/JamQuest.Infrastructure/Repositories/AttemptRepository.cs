using System.Globalization;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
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

        var weak = topicMetrics.Where(t => StudyRecommendationPolicy.IsWeakTopic(t.Accuracy)).Select(t => t.TopicName).Distinct().ToList();
        var streak = await Db.UserStreaks.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var topStudyActions = await BuildTopStudyActionsAsync(userId, masteryByTopic, topicMetrics, ct);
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
        IReadOnlyDictionary<int, TopicMastery> masteryByTopic,
        IReadOnlyCollection<TopicMetricDto> topicMetrics,
        CancellationToken ct)
    {
        var insights = await Db.StudentTopicInsights
            .AsNoTracking()
            .Include(i => i.Topic)
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);
        var insightsByTopic = insights.ToDictionary(i => i.TopicId);

        var combined = topicMetrics
            .Select(metric =>
            {
                masteryByTopic.TryGetValue(metric.TopicId, out var existingMastery);
                insightsByTopic.TryGetValue(metric.TopicId, out var insight);
                var masteryScore = existingMastery?.BestScore ?? metric.Accuracy;
                var recurrence = insight?.TopicRecurrenceRate
                    ?? (metric.Accuracy > 0 ? metric.Accuracy / 100.0 : 0.5);
                var yearsSince = insight?.YearsSinceLastAppearance ?? 0;
                var priority = StudyRecommendationPolicy.CalculateStudyPriority(masteryScore, recurrence, yearsSince);
                var advice = StudyRecommendationPolicy.GetTopicStudyAdvice(metric.TopicName, masteryScore);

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
            var action = StudyRecommendationPolicy.GetSkillPracticeAction(skill, accuracy);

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

    public async Task<List<ScoreTrendDto>> GetScoreTrendAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        string outcome,
        CancellationToken ct = default)
    {
        var query = BuildAttemptQuery(userId, subjectId, topicId, fromUtc, toUtc, attemptType, outcome);

        var attempts = await query
            .OrderBy(a => a.CompletedAt)
            .ToListAsync(ct);

        var grouped = attempts
            .GroupBy(a => GetBucketKey(a.CompletedAt!.Value, granularity))
            .OrderBy(g => g.Key)
            .Select(g => new ScoreTrendDto(
                g.Key,
                Math.Round(g.Average(a => (double)a.Score / a.TotalQuestions * 100.0), 1),
                g.Count(),
                g.Sum(a => a.TotalQuestions)))
            .ToList();

        return FillScoreBuckets(grouped, fromUtc, toUtc, granularity);
    }

    public async Task<List<AttemptVolumeDto>> GetAttemptVolumeAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        CancellationToken ct = default)
    {
        var query = BuildAttemptQuery(userId, subjectId, topicId, fromUtc, toUtc, attemptType, "all");

        var attempts = await query
            .OrderBy(a => a.CompletedAt)
            .ToListAsync(ct);

        var grouped = attempts
            .GroupBy(a => GetBucketKey(a.CompletedAt!.Value, granularity))
            .OrderBy(g => g.Key)
            .Select(g => new AttemptVolumeDto(
                g.Key,
                g.Count(),
                g.Count(a => (double)a.Score / a.TotalQuestions * 100.0 >= 60.0),
                g.Count(a => (double)a.Score / a.TotalQuestions * 100.0 < 60.0)))
            .ToList();

        return FillVolumeBuckets(grouped, fromUtc, toUtc, granularity);
    }

    public async Task<List<AccuracyTrendDto>> GetAccuracyTrendAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        CancellationToken ct = default)
    {
        var query = Db.AttemptAnswers
            .AsNoTracking()
            .Where(a => a.Attempt.UserId == userId
                && a.Attempt.CompletedAt.HasValue
                && a.Attempt.CompletedAt.Value >= fromUtc
                && a.Attempt.CompletedAt.Value <= toUtc.AddDays(1).AddTicks(-1)
                && a.Attempt.TotalQuestions > 0
                && a.SelectedOptionId.HasValue);

        if (attemptType == "practice")
            query = query.Where(a => a.Attempt.AttemptType != "utme_mock");
        else if (attemptType == "mock")
            query = query.Where(a => a.Attempt.AttemptType == "utme_mock");

        if (subjectId.HasValue)
            query = query.Where(a => a.Attempt.SubjectId == subjectId.Value);

        if (topicId.HasValue)
            query = query.Where(a => a.Question.TopicId == topicId.Value);

        var answers = await query
            .OrderBy(a => a.Attempt.CompletedAt)
            .ToListAsync(ct);

        var grouped = answers
            .GroupBy(a => GetBucketKey(a.Attempt.CompletedAt!.Value, granularity))
            .OrderBy(g => g.Key)
            .Select(g => new AccuracyTrendDto(
                g.Key,
                g.Count() == 0 ? 0 : Math.Round(g.Count(a => a.IsCorrect) * 100.0 / g.Count(), 1),
                g.Count(),
                g.Count(a => a.IsCorrect)))
            .ToList();

        return FillAccuracyBuckets(grouped, fromUtc, toUtc, granularity);
    }

    public async Task<List<StudyTimeDto>> GetStudyTimeAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        CancellationToken ct = default)
    {
        var query = Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId
                && a.CompletedAt.HasValue
                && a.CompletedAt.Value >= fromUtc
                && a.CompletedAt.Value <= toUtc.AddDays(1).AddTicks(-1)
                && a.TimeSpentSeconds > 0);

        if (attemptType == "practice")
            query = query.Where(a => a.AttemptType != "utme_mock");
        else if (attemptType == "mock")
            query = query.Where(a => a.AttemptType == "utme_mock");

        if (subjectId.HasValue)
            query = query.Where(a => a.SubjectId == subjectId.Value);

        if (topicId.HasValue)
            query = query.Where(a => a.TopicId == topicId.Value
                || (a.TopicId == null && a.SelectedQuestions.Any(aq => aq.Question.TopicId == topicId.Value)));

        var attempts = await query
            .OrderBy(a => a.CompletedAt)
            .ToListAsync(ct);

        var grouped = attempts
            .GroupBy(a => GetBucketKey(a.CompletedAt!.Value, granularity))
            .OrderBy(g => g.Key)
            .Select(g => new StudyTimeDto(
                g.Key,
                g.Sum(a => a.TimeSpentSeconds),
                g.Count()))
            .ToList();

        return FillStudyTimeBuckets(grouped, fromUtc, toUtc, granularity);
    }

    public async Task<List<MasteryByTopicDto>> GetMasteryByTopicAsync(
        int userId,
        int? subjectId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default)
    {
        var masteryQuery = Db.TopicMasteries
            .AsNoTracking()
            .Include(m => m.Topic)
            .Where(m => m.UserId == userId);

        if (subjectId.HasValue)
            masteryQuery = masteryQuery.Where(m => m.Topic.SubjectId == subjectId.Value);

        var masteries = await masteryQuery.ToListAsync(ct);

        var attemptQuery = Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId
                && a.CompletedAt.HasValue
                && a.CompletedAt.Value >= fromUtc
                && a.CompletedAt.Value <= toUtc.AddDays(1).AddTicks(-1)
                && a.AttemptType != "utme_mock"
                && a.TotalQuestions > 0);

        if (subjectId.HasValue)
            attemptQuery = attemptQuery.Where(a => a.SubjectId == subjectId.Value);

        var attemptCounts = await attemptQuery
            .GroupBy(a => a.TopicId)
            .Select(g => new { TopicId = g.Key, AttemptCount = g.Count() })
            .ToListAsync(ct);

        var attemptCountByTopic = attemptCounts.ToDictionary(g => g.TopicId ?? 0, g => g.AttemptCount);

        return masteries
            .Select(m => new MasteryByTopicDto(
                m.TopicId,
                m.Topic.Name,
                m.BestScore,
                attemptCountByTopic.TryGetValue(m.TopicId, out var attempts) ? attempts : 0,
                m.IsMastered))
            .OrderByDescending(t => t.BestScore)
            .ToList();
    }

    private IQueryable<Attempt> BuildAttemptQuery(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string attemptType,
        string outcome)
    {
        var query = Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId
                && a.CompletedAt.HasValue
                && a.CompletedAt.Value >= fromUtc
                && a.CompletedAt.Value <= toUtc.AddDays(1).AddTicks(-1)
                && a.TotalQuestions > 0);

        if (attemptType == "practice")
            query = query.Where(a => a.AttemptType != "utme_mock");
        else if (attemptType == "mock")
            query = query.Where(a => a.AttemptType == "utme_mock");

        if (subjectId.HasValue)
            query = query.Where(a => a.SubjectId == subjectId.Value);

        if (topicId.HasValue)
            query = query.Where(a => a.TopicId == topicId.Value
                || (a.TopicId == null && a.SelectedQuestions.Any(aq => aq.Question.TopicId == topicId.Value)));

        if (outcome == "passed")
            query = query.Where(a => (double)a.Score / a.TotalQuestions * 100.0 >= 60.0);
        else if (outcome == "failed")
            query = query.Where(a => (double)a.Score / a.TotalQuestions * 100.0 < 60.0);

        return query;
    }

    private static string GetBucketKey(DateTime date, string granularity) =>
        granularity switch
        {
            "week" => $"W{ISOWeek.GetWeekOfYear(date):D2}-{date:yyyy}",
            "month" => date.ToString("yyyy-MM"),
            _ => date.ToString("yyyy-MM-dd")
        };

    private static List<string> EnumerateBuckets(DateTime from, DateTime to, string granularity)
    {
        var keys = new List<string>();
        var current = from.Date;
        var end = to.Date;

        while (current <= end)
        {
            keys.Add(GetBucketKey(current, granularity));
            current = granularity switch
            {
                "week" => current.AddDays(7),
                "month" => current.AddMonths(1),
                _ => current.AddDays(1)
            };
        }

        return keys;
    }

    private static List<ScoreTrendDto> FillScoreBuckets(
        List<ScoreTrendDto> existing,
        DateTime from,
        DateTime to,
        string granularity)
    {
        var byPeriod = existing.ToDictionary(b => b.Period, b => b);
        return EnumerateBuckets(from, to, granularity)
            .Select(key => byPeriod.TryGetValue(key, out var bucket)
                ? bucket
                : new ScoreTrendDto(key, 0, 0, 0))
            .ToList();
    }

    private static List<AttemptVolumeDto> FillVolumeBuckets(
        List<AttemptVolumeDto> existing,
        DateTime from,
        DateTime to,
        string granularity)
    {
        var byPeriod = existing.ToDictionary(b => b.Period, b => b);
        return EnumerateBuckets(from, to, granularity)
            .Select(key => byPeriod.TryGetValue(key, out var bucket)
                ? bucket
                : new AttemptVolumeDto(key, 0, 0, 0))
            .ToList();
    }

    private static List<AccuracyTrendDto> FillAccuracyBuckets(
        List<AccuracyTrendDto> existing,
        DateTime from,
        DateTime to,
        string granularity)
    {
        var byPeriod = existing.ToDictionary(b => b.Period, b => b);
        return EnumerateBuckets(from, to, granularity)
            .Select(key => byPeriod.TryGetValue(key, out var bucket)
                ? bucket
                : new AccuracyTrendDto(key, 0, 0, 0))
            .ToList();
    }

    private static List<StudyTimeDto> FillStudyTimeBuckets(
        List<StudyTimeDto> existing,
        DateTime from,
        DateTime to,
        string granularity)
    {
        var byPeriod = existing.ToDictionary(b => b.Period, b => b);
        return EnumerateBuckets(from, to, granularity)
            .Select(key => byPeriod.TryGetValue(key, out var bucket)
                ? bucket
                : new StudyTimeDto(key, 0, 0))
            .ToList();
    }
}
