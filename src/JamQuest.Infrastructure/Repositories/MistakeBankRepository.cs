using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class MistakeBankRepository : Repository<MistakeBankEntry>, IMistakeBankRepository
{
    public MistakeBankRepository(AppDbContext db) : base(db) { }

    public Task<List<MistakeBankEntry>> GetActiveForUserMatchingQuestionsOrModelsAsync(
        int userId,
        IReadOnlyCollection<int> questionIds,
        IReadOnlyCollection<int> questionModelIds,
        CancellationToken ct = default)
    {
        if (questionIds.Count == 0 && questionModelIds.Count == 0)
            return Task.FromResult<List<MistakeBankEntry>>([]);

        var query = Db.MistakeBankEntries
            .Include(m => m.Question)
            .ThenInclude(q => q.ModelInstances)
            .Include(m => m.Topic)
            .Where(m => m.UserId == userId && m.Status == MistakeStatus.Active);

        if (questionIds.Count > 0 && questionModelIds.Count > 0)
        {
            query = query.Where(m =>
                questionIds.Contains(m.QuestionId)
                || m.Question.ModelInstances.Any(mi => questionModelIds.Contains(mi.QuestionModelId)));
        }
        else if (questionIds.Count > 0)
        {
            query = query.Where(m => questionIds.Contains(m.QuestionId));
        }
        else
        {
            query = query.Where(m => m.Question.ModelInstances.Any(mi => questionModelIds.Contains(mi.QuestionModelId)));
        }

        return query.AsSplitQuery().ToListAsync(ct);
    }

    public Task<List<MistakeBankEntry>> GetActiveForUserByScopeAsync(
        int userId,
        int subjectId,
        int? topicId,
        CancellationToken ct = default)
    {
        var query = Db.MistakeBankEntries
            .AsNoTracking()
            .Include(m => m.Question)
            .ThenInclude(q => q.ModelInstances)
            .Include(m => m.Topic)
            .Where(m => m.UserId == userId
                && m.Status == MistakeStatus.Active
                && m.Topic.SubjectId == subjectId);

        if (topicId.HasValue)
            query = query.Where(m => m.TopicId == topicId.Value);

        return query
            .OrderByDescending(m => m.TimesMissed)
            .ThenByDescending(m => m.LastMissedAt)
            .AsSplitQuery()
            .ToListAsync(ct);
    }

    public Task<MistakeBankEntry?> GetByUserAndQuestionAsync(int userId, int questionId, CancellationToken ct = default) =>
        Db.MistakeBankEntries
            .Include(m => m.Question)
            .Include(m => m.Topic)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.QuestionId == questionId, ct);

    public Task<List<MistakeBankEntry>> GetByUserAndQuestionsAsync(
        int userId,
        IReadOnlyCollection<int> questionIds,
        CancellationToken ct = default)
    {
        if (questionIds.Count == 0)
            return Task.FromResult<List<MistakeBankEntry>>([]);

        return Db.MistakeBankEntries
            .Where(m => m.UserId == userId && questionIds.Contains(m.QuestionId))
            .ToListAsync(ct);
    }

    public async Task<PagedResult<MistakeBankItemDto>> GetByStatusAsync(int userId, string status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = Db.MistakeBankEntries
            .AsNoTracking()
            .Include(m => m.Question)
            .Include(m => m.Topic)
            .Where(m => m.UserId == userId);

        if (status == "active")
            query = query.Where(m => m.Status == MistakeStatus.Active);
        else if (status == "resolved")
            query = query.Where(m => m.Status == MistakeStatus.Resolved);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(m => m.Status == MistakeStatus.Active)
            .ThenByDescending(m => m.TimesMissed)
            .ThenByDescending(m => m.LastMissedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MistakeBankItemDto(
                m.Id,
                m.QuestionId,
                m.Question.QuestionText,
                m.TopicId,
                m.Topic.Name,
                m.Status.ToString().ToLowerInvariant(),
                m.ConsecutiveCorrect,
                m.TimesMissed,
                m.RelapseCount,
                m.FirstMissedAt,
                m.LastMissedAt,
                m.LastCorrectAt,
                m.ResolvedAt))
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResult<MistakeBankItemDto>(items, page, pageSize, total, totalPages);
    }

    public async Task<MistakeBankCountsDto> GetCountsAsync(int userId, CancellationToken ct = default)
    {
        var counts = await Db.MistakeBankEntries
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Active = g.Count(m => m.Status == MistakeStatus.Active),
                Resolved = g.Count(m => m.Status == MistakeStatus.Resolved),
                Relapses = g.Sum(m => m.RelapseCount)
            })
            .FirstOrDefaultAsync(ct);

        return counts is null
            ? new MistakeBankCountsDto(0, 0, 0)
            : new MistakeBankCountsDto(counts.Active, counts.Resolved, counts.Relapses);
    }
}
