using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class QuestionRepository : Repository<Question>, IQuestionRepository
{
    public QuestionRepository(AppDbContext db) : base(db) { }

    public Task<List<Question>> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Where(q => q.SubtopicId == subtopicId)
            .OrderBy(q => q.Id)
            .ToListAsync(ct);

    public async Task<List<(string ExamReference, string QuestionText)>> GetIdentitiesBySubtopicIdAsync(
        int subtopicId,
        CancellationToken ct = default)
    {
        var rows = await Db.Questions
            .AsNoTracking()
            .Where(q => q.SubtopicId == subtopicId)
            .Select(q => new { q.ExamReference, q.QuestionText })
            .ToListAsync(ct);

        return rows.Select(r => (r.ExamReference, r.QuestionText)).ToList();
    }

    public async Task<PagedResult<QuestionDto>> GetPagedBySubtopicIdAsync(
        int subtopicId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = Db.Questions
            .AsNoTracking()
            .Where(q => q.SubtopicId == subtopicId);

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

    public Task<int> CountBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        Db.Questions.AsNoTracking().CountAsync(q => q.SubtopicId == subtopicId, ct);

    public Task<int> CountBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.Questions.AsNoTracking().CountAsync(q => q.Subtopic.Topic.SubjectId == subjectId, ct);

    public Task<Dictionary<int, int>> GetCountsBySubtopicsAsync(
        IReadOnlyCollection<int> subtopicIds,
        CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Where(q => subtopicIds.Contains(q.SubtopicId))
            .GroupBy(q => q.SubtopicId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

    public Task<List<Question>> GetByIdsForAttemptAsync(
        int subjectId,
        int? subtopicId,
        IReadOnlyCollection<int> questionIds,
        CancellationToken ct = default)
    {
        var query = Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Include(q => q.Subtopic)
            .Where(q => q.Subtopic.Topic.SubjectId == subjectId && questionIds.Contains(q.Id));

        if (subtopicId.HasValue)
            query = query.Where(q => q.SubtopicId == subtopicId.Value);

        return query.ToListAsync(ct);
    }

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
            var pattern = $"%{examReference}%";
            query = query.Where(q => EF.Functions.ILike(q.ExamReference, pattern));
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var pattern = $"%{searchText}%";
            query = query.Where(q => EF.Functions.ILike(q.QuestionText, pattern));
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
                q.Subtopic.Topic.Subject.Name,
                q.Subtopic.Topic.Name,
                q.Subtopic.Name))
            .ToListAsync(ct);
    }

    public Task<List<Question>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Include(q => q.Subtopic)
            .ThenInclude(st => st.Topic)
            .ThenInclude(t => t.Subject)
            .Where(q => q.Subtopic.Topic.SubjectId == subjectId)
            .AsSplitQuery()
            .ToListAsync(ct);

    public Task<List<Question>> GetByTopicIdAsync(int topicId, CancellationToken ct = default) =>
        Db.Questions
            .AsNoTracking()
            .Include(q => q.Options)
            .Where(q => q.Subtopic.TopicId == topicId)
            .ToListAsync(ct);
}
