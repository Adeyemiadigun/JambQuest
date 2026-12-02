using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class QuestionRepository : Repository<Question>, IQuestionRepository
{
    public QuestionRepository(AppDbContext db) : base(db) { }

    public Task<List<Question>> GetByTopicIdAsync(int topicId, CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Where(q => q.TopicId == topicId)
            .OrderBy(q => q.Id)
            .ToListAsync(ct);

    public async Task<List<(string ExamReference, string QuestionText)>> GetIdentitiesByTopicIdAsync(
        int topicId,
        CancellationToken ct = default)
    {
        var rows = await Db.Questions
            .AsNoTracking()
            .Where(q => q.TopicId == topicId)
            .Select(q => new { q.ExamReference, q.QuestionText })
            .ToListAsync(ct);

        return rows.Select(r => (r.ExamReference, r.QuestionText)).ToList();
    }

    public async Task<PagedResult<QuestionDto>> GetPagedByTopicIdAsync(
        int topicId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = Db.Questions
            .AsNoTracking()
            .Where(q => q.TopicId == topicId);

        var totalCount = await query.CountAsync(ct);
        if (totalCount == 0)
            return PagedResult<QuestionDto>.Empty(page, pageSize);

        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        if (page > totalPages)
            return new PagedResult<QuestionDto>([], page, pageSize, totalCount, totalPages);

        var items = await query
            .OrderBy(q => q.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(q => new QuestionDto(
                q.Id,
                q.QuestionText,
                null, // Never expose explanations before attempt submission
                q.ImageUrl,
                q.Difficulty,
                q.Year,
                q.ExamReference,
                q.HasDiagram,
                q.DiagramDescription,
                q.Options
                    .OrderBy(o => o.OptionLetter)
                    .Select(o => new QuestionOptionDto(o.Id, o.OptionLetter, o.OptionText))
                    .ToList()))
            .ToListAsync(ct);

        return new PagedResult<QuestionDto>(items, page, pageSize, totalCount, totalPages);
    }

    public Task<int> CountByTopicIdAsync(int topicId, CancellationToken ct = default) =>
        Db.Questions.AsNoTracking().CountAsync(q => q.TopicId == topicId, ct);

    public Task<int> CountBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.Questions.AsNoTracking().CountAsync(q => q.Topic.SubjectId == subjectId, ct);

    public Task<Dictionary<int, int>> GetCountsByTopicsAsync(
        IReadOnlyCollection<int> topicIds,
        CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Where(q => topicIds.Contains(q.TopicId))
            .GroupBy(q => q.TopicId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

    public Task<List<Question>> GetByIdsForAttemptAsync(
        int subjectId,
        int? topicId,
        IReadOnlyCollection<int> questionIds,
        CancellationToken ct = default)
    {
        var query = Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Include(q => q.Topic)
            .Include(q => q.ModelInstances)
            .Where(q => q.Topic.SubjectId == subjectId && questionIds.Contains(q.Id));

        if (topicId.HasValue)
            query = query.Where(q => q.TopicId == topicId.Value);

        return query.ToListAsync(ct);
    }

    public Task<List<Question>> GetByIdsForMockAttemptAsync(IReadOnlyCollection<int> questionIds, CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Include(q => q.Topic)
            .ThenInclude(t => t.Subject)
            .Include(q => q.ModelInstances)
            .Where(q => questionIds.Contains(q.Id))
            .AsSplitQuery()
            .ToListAsync(ct);

    public override Task<Question?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Db.Questions
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id, ct);

    public Task<List<AdminQuestionSummaryDto>> SearchForAdminAsync(
        string? examReference,
        string? searchText,
        int limit,
        CancellationToken ct = default)
    {
        var query = Db.Questions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(examReference))
        {
            var pattern = $"%{EscapeLikePattern(examReference)}%";
            query = query.Where(q => EF.Functions.ILike(q.ExamReference, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var pattern = $"%{EscapeLikePattern(searchText)}%";
            query = query.Where(q => EF.Functions.ILike(q.QuestionText, pattern, "\\"));
        }

        return query
            .OrderBy(q => q.Id)
            .Take(limit)
            .Select(q => new AdminQuestionSummaryDto(
                q.Id,
                q.QuestionText,
                q.ExamReference,
                q.Year,
                q.HasDiagram,
                q.ImageUrl,
                q.Topic.Subject.Name,
                q.Topic.Name))
            .ToListAsync(ct);
    }

    public async Task<QuestionPoolAvailabilityDto> GetPoolAvailabilityAsync(int userId, int subjectId, int? topicId, CancellationToken ct = default)
    {
        var pool = Db.Questions.AsNoTracking()
            .Where(q => q.Topic.SubjectId == subjectId);
        if (topicId.HasValue)
            pool = pool.Where(q => q.TopicId == topicId.Value);

        var total = await pool.CountAsync(ct);
        var previouslyAnswered = await pool.CountAsync(
            q => Db.AttemptAnswers.Any(a =>
                a.QuestionId == q.Id
                && a.Attempt.UserId == userId
                && a.Attempt.CompletedAt.HasValue
                && a.SelectedOptionId.HasValue),
            ct);
        var unseen = total - previouslyAnswered;
        return new QuestionPoolAvailabilityDto(
            subjectId,
            topicId,
            total,
            previouslyAnswered,
            unseen,
            total > 0 && unseen == 0);
    }

    public async Task<List<Question>> SelectForAttemptAsync(int userId, int subjectId, int? topicId, bool includePreviouslyAttempted, int count, CancellationToken ct = default)
    {
        var selectedIds = await SelectIdsForAttemptAsync(userId, subjectId, topicId, includePreviouslyAttempted, count, ct);
        if (selectedIds.Count == 0)
            return [];

        var byId = await Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Where(q => selectedIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, ct);

        return selectedIds
            .Where(byId.ContainsKey)
            .Select(id => byId[id])
            .ToList();
    }

    public Task<List<Question>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Include(q => q.Topic)
            .ThenInclude(t => t.Subject)
            .Where(q => q.Topic.SubjectId == subjectId)
            .AsSplitQuery()
            .ToListAsync(ct);

    public Task<List<Question>> GetSiblingsByModelIdsAsync(
        int subjectId,
        int? topicId,
        IReadOnlyCollection<int> modelIds,
        CancellationToken ct = default)
    {
        if (modelIds.Count == 0)
            return Task.FromResult<List<Question>>([]);

        var query = Db.Questions
            .AsNoTracking()
            .Include(q => q.ModelInstances)
            .Where(q => q.Topic.SubjectId == subjectId
                && q.ModelInstances.Any(mi => modelIds.Contains(mi.QuestionModelId)));

        if (topicId.HasValue)
            query = query.Where(q => q.TopicId == topicId.Value);

        return query.AsSplitQuery().ToListAsync(ct);
    }

    public async Task<Dictionary<int, List<int>>> GetIdsByTopicIdsAsync(
        IReadOnlyCollection<int> topicIds,
        CancellationToken ct = default)
    {
        if (topicIds.Count == 0)
            return [];

        var rows = await Db.Questions
            .AsNoTracking()
            .Where(q => topicIds.Contains(q.TopicId))
            .OrderBy(q => q.Id)
            .Select(q => new { q.TopicId, q.Id })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.TopicId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
    }

    public async Task<List<int>> SelectIdsForAttemptAsync(
        int userId,
        int subjectId,
        int? topicId,
        bool includePreviouslyAttempted,
        int count,
        CancellationToken ct = default)
    {
        var pool = Db.Questions
            .AsNoTracking()
            .Where(q => q.Topic.SubjectId == subjectId);
        if (topicId.HasValue)
            pool = pool.Where(q => q.TopicId == topicId.Value);

        if (!includePreviouslyAttempted)
        {
            pool = pool.Where(q => !Db.AttemptAnswers.Any(a =>
                a.QuestionId == q.Id
                && a.Attempt.UserId == userId
                && a.Attempt.CompletedAt.HasValue
                && a.SelectedOptionId.HasValue));
        }

        var eligibleIds = await pool.Select(q => q.Id).ToListAsync(ct);
        if (eligibleIds.Count == 0)
            return [];

        var requested = Math.Min(Math.Max(count, 1), eligibleIds.Count);
        return eligibleIds
            .OrderBy(_ => Random.Shared.Next())
            .Take(requested)
            .ToList();
    }

    private static string EscapeLikePattern(string input) =>
        input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}