using System.Text.Json;
using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class UtmeMockRepository : IUtmeMockRepository
{
    private readonly AppDbContext _db;

    public UtmeMockRepository(AppDbContext db) => _db = db;

    public async Task<List<Question>> SelectWeightedMockQuestionsAsync(
        IReadOnlyCollection<int> subjectIds,
        int? seed,
        CancellationToken ct = default)
    {
        var subjects = await _db.Subjects
            .AsNoTracking()
            .Where(s => subjectIds.Contains(s.Id) && s.IsActive)
            .ToListAsync(ct);
        if (subjects.Count != subjectIds.Count)
            throw new InvalidOperationException("One or more selected subjects are inactive or missing.");

        // UTME presents English first, then the selected science subjects.
        var requestedOrder = subjectIds.ToList();
        var orderedSubjects = subjects
            .OrderByDescending(s => IsEnglish(s))
            .ThenBy(s => requestedOrder.IndexOf(s.Id))
            .ToList();

        var selectedIds = new List<int>(UtmeMockScoring.TotalQuestions);
        var random = seed.HasValue ? new Random(seed.Value) : Random.Shared;

        foreach (var subject in orderedSubjects)
        {
            var count = IsEnglish(subject) ? UtmeMockScoring.EnglishQuestions : UtmeMockScoring.ScienceQuestions;
            var candidates = await _db.Questions
                .AsNoTracking()
                .Where(q => q.Topic.SubjectId == subject.Id)
                .OrderBy(q => q.Id)
                .Select(q => new { q.Id, q.TopicId, q.ExamReference })
                .ToListAsync(ct);

            var uniqueCandidates = candidates
                .GroupBy(q => string.IsNullOrWhiteSpace(q.ExamReference) ? $"id:{q.Id}" : q.ExamReference)
                .Select(g => g.OrderBy(q => q.Id).First())
                .ToList();
            if (uniqueCandidates.Count < count)
                throw new InvalidOperationException($"Subject {subject.Name} has {uniqueCandidates.Count} distinct questions, but {count} are required.");

            var trends = await _db.TopicTrends
                .AsNoTracking()
                .Where(t => t.SubjectId == subject.Id)
                .GroupBy(t => t.TopicId)
                .Select(g => new { TopicId = g.Key, Weight = g.Max(t => t.RecurrenceRate) })
                .ToDictionaryAsync(x => x.TopicId, x => x.Weight, ct);

            var pools = uniqueCandidates
                .GroupBy(q => q.TopicId)
                .OrderBy(g => g.Key)
                .Select(g => new WeightedPool<int>(
                    g.Key,
                    trends.TryGetValue(g.Key, out var weight) ? Math.Max(weight, RecurrenceWeightedSampler.MinimumWeight) : 1,
                    g.Select(q => q.Id).OrderBy(_ => random.Next()).ToList()))
                .ToList();

            var topicSample = RecurrenceWeightedSampler.Sample(pools, count, random);
            selectedIds.AddRange(topicSample.OrderBy(_ => random.Next()));
        }

        var selectedById = await _db.Questions
            .AsNoTracking()
            .Where(q => selectedIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, ct);

        return selectedIds
            .Where(selectedById.ContainsKey)
            .Select(id => selectedById[id])
            .ToList();
    }

    private static bool IsEnglish(Subject subject) =>
        subject.Code.Equals("ENG", StringComparison.OrdinalIgnoreCase)
        || subject.Name.Contains("English", StringComparison.OrdinalIgnoreCase);

    public async Task AddSummaryAsync(UtmeMockSummary summary, CancellationToken ct = default) =>
        await _db.UtmeMockSummaries.AddAsync(summary, ct);

    public async Task<UtmeMockSummaryDto> CompleteSummaryAsync(
        int attemptId,
        int userId,
        double projectedScore,
        double? first30Accuracy,
        double? last30Accuracy,
        int timedAnswerCount,
        string subjectBreakdownJson,
        CancellationToken ct = default)
    {
        var summary = await _db.UtmeMockSummaries
            .SingleOrDefaultAsync(s => s.AttemptId == attemptId && s.UserId == userId, ct)
            ?? throw new InvalidOperationException("Mock summary was not created for this attempt.");

        summary.Complete(projectedScore, first30Accuracy, last30Accuracy, timedAnswerCount, subjectBreakdownJson, DateTime.UtcNow);
        return ToDto(summary);
    }

    public async Task<UtmeMockSummaryDto?> GetSummaryAsync(int userId, int attemptId, CancellationToken ct = default)
    {
        var summary = await _db.UtmeMockSummaries
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId && s.AttemptId == attemptId, ct);
        return summary is null ? null : ToDto(summary);
    }

    public async Task<PagedResult<UtmeMockSummaryDto>> GetHistoryAsync(int userId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _db.UtmeMockSummaries.AsNoTracking()
            .Where(s => s.UserId == userId && s.CompletedAt.HasValue)
            .OrderByDescending(s => s.CompletedAt)
            .ThenByDescending(s => s.Id);
        var total = await query.CountAsync(ct);
        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<UtmeMockSummaryDto>(
            rows.Select(ToDto).ToList(),
            page,
            pageSize,
            total,
            (int)Math.Ceiling(total / (double)pageSize));
    }

    private static UtmeMockSummaryDto ToDto(UtmeMockSummary summary)
    {
        var breakdown = JsonSerializer.Deserialize<List<UtmeMockSubjectBreakdownJson>>(summary.SubjectBreakdownJson) ?? [];
        return new UtmeMockSummaryDto(
            summary.AttemptId,
            summary.TargetCutoff,
            summary.ProjectedScore,
            summary.GapToCutoff,
            summary.CutoffStatus,
            summary.First30Accuracy,
            summary.Last30Accuracy,
            summary.AccuracyDrop,
            summary.FatigueLevel,
            summary.TimedAnswerCount,
            breakdown.Select(b => new UtmeMockSubjectBreakdownDto(
                b.SubjectId,
                b.Name,
                b.Correct,
                b.Total,
                b.Percentage,
                b.ProjectedContribution)).ToList(),
            summary.CompletedAt,
            BuildFatigueDiagnosis(summary.FatigueLevel));
    }

    private static string BuildFatigueDiagnosis(string fatigueLevel) => fatigueLevel switch
    {
        "none" => "Your accuracy held steady across the mock, so fatigue is not limiting your score yet.",
        "mild" => "Your accuracy dipped slightly in the final 30 minutes. Take short mental breaks between subjects.",
        "moderate" => "Your accuracy dropped noticeably late in the mock. Build stamina with timed two-hour practice blocks.",
        "severe" => "Your accuracy collapsed in the final 30 minutes. Practise full-length timed mocks and rest before exam day.",
        _ => "Not enough timed answers were submitted to assess exam fatigue."
    };

    private sealed record UtmeMockSubjectBreakdownJson(
        int SubjectId,
        string Name,
        int Correct,
        int Total,
        double Percentage,
        double ProjectedContribution);
}
