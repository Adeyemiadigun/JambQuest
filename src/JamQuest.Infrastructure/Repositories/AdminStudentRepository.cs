using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class AdminStudentRepository(
    AppDbContext db,
    IAttemptRepository attemptRepository,
    IUtmeMockRepository mockRepository,
    IAttemptErrorTagRepository errorTagRepository) : IAdminStudentRepository
{
    private const string MockAttemptType = "utme_mock";
    private const double PassThresholdPercentage = 60;

    public async Task<PagedResult<AdminStudentRowDto>> GetRosterAsync(
        AdminStudentRosterFilter filter,
        DateTime utcNow,
        CancellationToken ct = default)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("UTC timestamp required.", nameof(utcNow));

        var activeCutoff = utcNow.AddDays(-StudentActivityStatus.ActiveWindowDays);
        var idleCutoff = utcNow.AddDays(-StudentActivityStatus.IdleWindowDays);

        var students = db.Users.AsNoTracking().Where(u => u.Role == UserRoles.Student);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            students = students.Where(u => u.Email.Contains(term));
        }

        // Status buckets are expressed in SQL so the page cut happens after filtering.
        students = filter.Status switch
        {
            StudentActivityStatus.Active => students.Where(u =>
                u.LastActiveAt != null && u.LastActiveAt >= activeCutoff),
            StudentActivityStatus.Idle => students.Where(u =>
                u.LastActiveAt != null && u.LastActiveAt < activeCutoff && u.LastActiveAt >= idleCutoff),
            StudentActivityStatus.Dormant => students.Where(u =>
                (u.LastActiveAt == null && u.Attempts.Any(a => a.CompletedAt != null))
                || (u.LastActiveAt != null && u.LastActiveAt < idleCutoff)),
            StudentActivityStatus.NeverActive => students.Where(u =>
                u.LastActiveAt == null && !u.Attempts.Any(a => a.CompletedAt != null)),
            _ => students
        };

        // Sort on the entity, then project. Pushing the RosterProjection constructor into
        // ORDER BY is what EF Core refuses to translate, so the projection must be the
        // final step of the query.
        var ordered = ApplySort(students, filter.Sort, filter.Direction);

        var total = await ordered.CountAsync(ct);

        var rows = await ordered
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(u => new RosterProjection(
                u.Id,
                u.Email,
                u.CreatedAt,
                u.LastActiveAt,
                u.IsActive,
                u.Attempts.Count(a => a.CompletedAt != null),
                u.Attempts.Count(a => a.CompletedAt != null && a.AttemptType != MockAttemptType),
                u.Attempts.Count(a => a.CompletedAt != null && a.AttemptType == MockAttemptType),
                u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.TimeSpentSeconds) ?? 0,
                u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.Score) ?? 0,
                u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.TotalQuestions) ?? 0,
                u.Attempts.Count(a => a.CompletedAt != null
                    && a.TotalQuestions > 0
                    && a.Score * 100 >= a.TotalQuestions * 60),
                u.Attempts.Where(a => a.CompletedAt != null).Max(a => (DateTime?)a.CompletedAt),
                u.Streak == null ? 0 : u.Streak.CurrentStreak,
                u.Streak == null ? 0 : u.Streak.LongestStreak))
            .ToListAsync(ct);

        return new PagedResult<AdminStudentRowDto>(
            rows.Select(row => ToRowDto(row, utcNow)).ToList(),
            filter.Page,
            filter.PageSize,
            total,
            (int)Math.Ceiling(total / (double)filter.PageSize));
    }

    public async Task<AdminStudentSummaryDto?> GetSummaryAsync(
        int userId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default)
    {
        var toUtcExclusive = toUtc.Date.AddDays(1);

        var profile = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId && u.Role == UserRoles.Student)
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.CreatedAt,
                u.LastActiveAt,
                u.IsActive,
                CurrentStreak = u.Streak == null ? 0 : u.Streak.CurrentStreak,
                LongestStreak = u.Streak == null ? 0 : u.Streak.LongestStreak
            })
            .FirstOrDefaultAsync(ct);

        if (profile is null) return null;

        var attempts = await db.Attempts.AsNoTracking()
            .Where(a => a.UserId == userId
                && a.CompletedAt != null
                && a.CompletedAt >= fromUtc
                && a.CompletedAt < toUtcExclusive)
            .Select(a => new AttemptRow(
                a.Id,
                a.CompletedAt,
                a.AttemptType,
                a.SubjectId,
                a.TopicId,
                a.Score,
                a.TotalQuestions,
                a.TimeSpentSeconds))
            .ToListAsync(ct);

        var answersInWindow = db.AttemptAnswers.AsNoTracking()
            .Where(x => x.Attempt.UserId == userId
                && x.Attempt.CompletedAt != null
                && x.Attempt.CompletedAt >= fromUtc
                && x.Attempt.CompletedAt < toUtcExclusive);

        var questionsAnswered = await answersInWindow.CountAsync(ct);
        var correctAnswers = await answersInWindow.CountAsync(x => x.IsCorrect, ct);

        var mockHistory = await mockRepository.GetHistoryAsync(userId, 1, 10, ct);
        var errorTaxonomy = await errorTagRepository.GetCategoryBreakdownAsync(userId, ct);

        var hasAnyAttempt = attempts.Count > 0
            || await db.Attempts.AsNoTracking()
                .AnyAsync(a => a.UserId == userId && a.CompletedAt != null, ct);

        var totalScore = attempts.Sum(a => a.Score);
        var totalQuestions = attempts.Sum(a => a.TotalQuestions);
        var passedCount = attempts.Count(a => a.Passed);

        var totals = new AdminStudentTotalsDto(
            attempts.Count,
            (int)Math.Round(attempts.Sum(a => a.TimeSpentSeconds) / 60.0),
            totalQuestions > 0 ? Math.Round(totalScore * 100.0 / totalQuestions, 1) : 0,
            attempts.Count > 0 ? Math.Round(passedCount / (double)attempts.Count, 3) : 0,
            questionsAnswered,
            questionsAnswered > 0 ? Math.Round(correctAnswers * 100.0 / questionsAnswered, 1) : 0,
            mockHistory.TotalCount);

        var subjectGroups = attempts
            .Where(a => a.SubjectId is not null)
            .GroupBy(a => a.SubjectId!.Value)
            .ToDictionary(
                g => g.Key,
                g => new SubjectAggregate(
                    g.Count(),
                    g.Sum(a => a.Score),
                    g.Sum(a => a.TotalQuestions)));

        var subjectAccuracy = (await answersInWindow
                .Where(x => x.Attempt.SubjectId != null)
                .GroupBy(x => x.Attempt.SubjectId!.Value)
                .Select(g => new
                {
                    SubjectId = g.Key,
                    Answered = g.Count(),
                    Correct = g.Count(x => x.IsCorrect)
                })
                .ToListAsync(ct))
            .ToDictionary(x => x.SubjectId, x => (x.Answered, x.Correct));

        var masteryRows = await db.TopicMasteries.AsNoTracking()
            .Where(m => m.UserId == userId)
            .Join(
                db.Topics.AsNoTracking(),
                m => m.TopicId,
                t => t.Id,
                (m, t) => new { t.SubjectId, m.BestScore })
            .ToListAsync(ct);

        var masteredBySubject = masteryRows
            .GroupBy(m => m.SubjectId)
            .ToDictionary(g => g.Key, g => g.Count(m => m.BestScore >= PassThresholdPercentage));

        var topicCounts = await db.Topics.AsNoTracking()
            .GroupBy(t => t.SubjectId)
            .Select(g => new { SubjectId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.SubjectId, x => x.Total, ct);

        var subjectIds = subjectGroups.Keys
            .Concat(masteredBySubject.Keys)
            .Distinct()
            .ToList();

        var subjectNames = await LoadSubjectNamesAsync(subjectIds, ct);

        var subjects = subjectIds
            .Select(subjectId =>
            {
                var aggregate = subjectGroups.GetValueOrDefault(subjectId)
                    ?? new SubjectAggregate(0, 0, 0);
                var accuracy = subjectAccuracy.GetValueOrDefault(subjectId);

                return new AdminStudentSubjectDto(
                    subjectId,
                    subjectNames.GetValueOrDefault(subjectId, $"Subject {subjectId}"),
                    aggregate.AttemptCount,
                    accuracy.Answered,
                    accuracy.Answered > 0
                        ? Math.Round(accuracy.Correct * 100.0 / accuracy.Answered, 1)
                        : 0,
                    aggregate.TotalQuestions > 0
                        ? Math.Round(aggregate.TotalScore * 100.0 / aggregate.TotalQuestions, 1)
                        : 0,
                    masteredBySubject.GetValueOrDefault(subjectId),
                    topicCounts.GetValueOrDefault(subjectId));
            })
            .OrderByDescending(s => s.AttemptCount)
            .ThenBy(s => s.SubjectName, StringComparer.Ordinal)
            .ToList();

        var recentRows = attempts
            .OrderByDescending(a => a.CompletedAt)
            .ThenByDescending(a => a.Id)
            .Take(20)
            .ToList();

        var recentSubjectNames = await LoadSubjectNamesAsync(
            recentRows.Where(a => a.SubjectId is not null).Select(a => a.SubjectId!.Value),
            ct);

        var recentTopicNames = await LoadTopicNamesAsync(
            recentRows.Where(a => a.TopicId is not null).Select(a => a.TopicId!.Value),
            ct);

        var recentAttempts = recentRows
            .Select(a => new AdminStudentAttemptDto(
                a.Id,
                a.CompletedAt,
                a.AttemptType,
                a.SubjectId is int subjectId
                    ? recentSubjectNames.GetValueOrDefault(subjectId)
                    : null,
                a.TopicId is int topicId
                    ? recentTopicNames.GetValueOrDefault(topicId)
                    : null,
                a.Score,
                a.TotalQuestions,
                a.Percentage,
                a.Passed,
                a.TimeSpentSeconds))
            .ToList();

        var mocks = mockHistory.Items
            .Select(m => new AdminStudentMockDto(
                m.AttemptId,
                m.CompletedAt,
                m.ProjectedScore,
                m.TargetCutoff,
                m.CutoffStatus,
                m.FatigueLevel))
            .ToList();

        // Weekly buckets keep the drill-down chart readable across a month or more.
        var scoreTrend = await attemptRepository.GetScoreTrendAsync(
            userId, null, null, fromUtc, toUtc, "week", "all", "all", ct);

        var studyTime = await attemptRepository.GetStudyTimeAsync(
            userId, null, null, fromUtc, toUtc, "week", "all", ct);

        var studentProfile = new AdminStudentProfileDto(
            profile.Id,
            profile.Email,
            profile.CreatedAt,
            profile.LastActiveAt,
            profile.IsActive,
            StudentActivityStatus.Classify(profile.LastActiveAt, DateTime.UtcNow, hasAnyAttempt),
            profile.CurrentStreak,
            profile.LongestStreak);

        return new AdminStudentSummaryDto(
            studentProfile,
            totals,
            subjects,
            recentAttempts,
            mocks,
            errorTaxonomy,
            scoreTrend,
            studyTime,
            fromUtc,
            toUtc);
    }

    public async Task<AdminStudentEngagementDto> GetEngagementAsync(
        int days,
        DateTime utcNow,
        CancellationToken ct = default)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("UTC timestamp required.", nameof(utcNow));

        var todayUtc = utcNow.Date;
        var last7Cutoff = utcNow.AddDays(-StudentActivityStatus.ActiveWindowDays);
        var last30Cutoff = utcNow.AddDays(-StudentActivityStatus.IdleWindowDays);
        var windowStart = todayUtc.AddDays(-(days - 1));
        var windowEndExclusive = todayUtc.AddDays(1);

        var students = db.Users.AsNoTracking().Where(u => u.Role == UserRoles.Student);

        var totalStudents = await students.CountAsync(ct);
        var activeToday = await students.CountAsync(
            u => u.LastActiveAt != null && u.LastActiveAt >= todayUtc, ct);
        var activeLast7 = await students.CountAsync(
            u => u.LastActiveAt != null && u.LastActiveAt >= last7Cutoff, ct);
        var activeLast30 = await students.CountAsync(
            u => u.LastActiveAt != null && u.LastActiveAt >= last30Cutoff, ct);
        var newLast7 = await students.CountAsync(u => u.CreatedAt >= last7Cutoff, ct);
        var newLast30 = await students.CountAsync(u => u.CreatedAt >= last30Cutoff, ct);
        var inactiveOver7Days = await students.CountAsync(
            u => u.LastActiveAt == null || u.LastActiveAt < last7Cutoff, ct);
        var neverActive = await students.CountAsync(
            u => u.LastActiveAt == null && !u.Attempts.Any(a => a.CompletedAt != null), ct);

        var recentAttempts = db.Attempts.AsNoTracking()
            .Where(a => a.CompletedAt != null && a.CompletedAt >= last7Cutoff);

        var attemptsLast7 = await recentAttempts.CountAsync(ct);
        var studySecondsLast7 = await recentAttempts.SumAsync(a => (int?)a.TimeSpentSeconds, ct) ?? 0;

        var secondsPerStudent = await recentAttempts
            .GroupBy(a => a.UserId)
            .Select(g => g.Sum(a => a.TimeSpentSeconds))
            .ToListAsync(ct);

        var dailyGroups = await db.Attempts.AsNoTracking()
            .Where(a => a.CompletedAt != null
                && a.CompletedAt >= windowStart
                && a.CompletedAt < windowEndExclusive)
            .GroupBy(a => a.CompletedAt!.Value.Date)
            .Select(g => new
            {
                Date = g.Key,
                AttemptingStudents = g.Select(x => x.UserId).Distinct().Count(),
                Attempts = g.Count(),
                Seconds = g.Sum(x => x.TimeSpentSeconds)
            })
            .ToListAsync(ct);

        var dailyLookup = dailyGroups.ToDictionary(
            g => DateOnly.FromDateTime(g.Date),
            g => g);

        var daily = new List<AdminStudentEngagementDayDto>(days);
        for (var offset = 0; offset < days; offset++)
        {
            var date = DateOnly.FromDateTime(windowStart.AddDays(offset));
            if (dailyLookup.TryGetValue(date, out var bucket))
            {
                daily.Add(new AdminStudentEngagementDayDto(
                    date.ToString("yyyy-MM-dd"),
                    bucket.AttemptingStudents,
                    bucket.Attempts,
                    (int)Math.Round(bucket.Seconds / 60.0)));
            }
            else
            {
                daily.Add(new AdminStudentEngagementDayDto(date.ToString("yyyy-MM-dd"), 0, 0, 0));
            }
        }

        return new AdminStudentEngagementDto(
            days,
            utcNow,
            totalStudents,
            activeToday,
            activeLast7,
            activeLast30,
            newLast7,
            newLast30,
            attemptsLast7,
            (int)Math.Round(studySecondsLast7 / 60.0),
            MedianMinutes(secondsPerStudent),
            inactiveOver7Days,
            neverActive,
            daily);
    }

    private static IOrderedQueryable<User> ApplySort(
        IQueryable<User> source,
        string sort,
        string direction)
    {
        var descending = direction == AdminStudentDirection.Descending;

        return (sort, descending) switch
        {
            (AdminStudentSort.Joined, true) => source
                .OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id),
            (AdminStudentSort.Joined, false) => source
                .OrderBy(u => u.CreatedAt).ThenBy(u => u.Id),

            (AdminStudentSort.Attempts, true) => source
                .OrderByDescending(u => u.Attempts.Count(a => a.CompletedAt != null))
                .ThenBy(u => u.Id),
            (AdminStudentSort.Attempts, false) => source
                .OrderBy(u => u.Attempts.Count(a => a.CompletedAt != null))
                .ThenBy(u => u.Id),

            (AdminStudentSort.StudyMinutes, true) => source
                .OrderByDescending(u => u.Attempts
                    .Where(a => a.CompletedAt != null)
                    .Sum(a => (int?)a.TimeSpentSeconds))
                .ThenBy(u => u.Id),
            (AdminStudentSort.StudyMinutes, false) => source
                .OrderBy(u => u.Attempts
                    .Where(a => a.CompletedAt != null)
                    .Sum(a => (int?)a.TimeSpentSeconds))
                .ThenBy(u => u.Id),

            // Guarded division: PostgreSQL raises on divide-by-zero rather than returning null.
            (AdminStudentSort.AverageScore, true) => source
                .OrderByDescending(u =>
                    u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.TotalQuestions) > 0
                        ? u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.Score) * 100.0
                            / u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.TotalQuestions)
                        : 0.0)
                .ThenBy(u => u.Id),
            (AdminStudentSort.AverageScore, false) => source
                .OrderBy(u =>
                    u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.TotalQuestions) > 0
                        ? u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.Score) * 100.0
                            / u.Attempts.Where(a => a.CompletedAt != null).Sum(a => (int?)a.TotalQuestions)
                        : 0.0)
                .ThenBy(u => u.Id),

            (AdminStudentSort.Streak, true) => source
                .OrderByDescending(u => u.Streak == null ? 0 : u.Streak.CurrentStreak)
                .ThenBy(u => u.Id),
            (AdminStudentSort.Streak, false) => source
                .OrderBy(u => u.Streak == null ? 0 : u.Streak.CurrentStreak)
                .ThenBy(u => u.Id),

            (AdminStudentSort.LastActive, false) => source
                .OrderBy(u => u.LastActiveAt ?? u.CreatedAt).ThenBy(u => u.Id),
            _ => source
                .OrderByDescending(u => u.LastActiveAt ?? u.CreatedAt).ThenBy(u => u.Id)
        };
    }

    private static AdminStudentRowDto ToRowDto(RosterProjection row, DateTime utcNow) => new(
        row.UserId,
        row.Email,
        row.JoinedAt,
        row.LastActiveAt,
        row.LastAttemptAt,
        row.IsActive,
        StudentActivityStatus.Classify(row.LastActiveAt, utcNow, row.AttemptCount > 0),
        row.AttemptCount,
        row.PracticeCount,
        row.MockCount,
        (int)Math.Round(row.StudySeconds / 60.0),
        row.TotalQuestions > 0 ? Math.Round(row.TotalScore * 100.0 / row.TotalQuestions, 1) : 0,
        row.AttemptCount > 0 ? Math.Round(row.PassedCount / (double)row.AttemptCount, 3) : 0,
        row.CurrentStreak,
        row.LongestStreak);

    private async Task<Dictionary<int, string>> LoadSubjectNamesAsync(
        IEnumerable<int> subjectIds,
        CancellationToken ct)
    {
        var ids = subjectIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        return await db.Subjects.AsNoTracking()
            .Where(s => ids.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, ct);
    }

    private async Task<Dictionary<int, string>> LoadTopicNamesAsync(
        IEnumerable<int> topicIds,
        CancellationToken ct)
    {
        var ids = topicIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        return await db.Topics.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name, ct);
    }

    private static int MedianMinutes(List<int> secondsPerStudent)
    {
        if (secondsPerStudent.Count == 0) return 0;

        var minutes = secondsPerStudent
            .Select(seconds => seconds / 60.0)
            .OrderBy(value => value)
            .ToList();

        var middle = minutes.Count / 2;
        var median = minutes.Count % 2 == 0
            ? (minutes[middle - 1] + minutes[middle]) / 2
            : minutes[middle];

        return (int)Math.Round(median);
    }

    private sealed record RosterProjection(
        int UserId,
        string Email,
        DateTime JoinedAt,
        DateTime? LastActiveAt,
        bool IsActive,
        int AttemptCount,
        int PracticeCount,
        int MockCount,
        int StudySeconds,
        int TotalScore,
        int TotalQuestions,
        int PassedCount,
        DateTime? LastAttemptAt,
        int CurrentStreak,
        int LongestStreak);

    private sealed record AttemptRow(
        int Id,
        DateTime? CompletedAt,
        string AttemptType,
        int? SubjectId,
        int? TopicId,
        int Score,
        int TotalQuestions,
        int TimeSpentSeconds)
    {
        public bool Passed => TotalQuestions > 0 && Score * 100 >= TotalQuestions * 60;
        public double Percentage => TotalQuestions > 0 ? Math.Round(Score * 100.0 / TotalQuestions, 1) : 0;
    }

    private sealed record SubjectAggregate(int AttemptCount, int TotalScore, int TotalQuestions);
}
