using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class StudyNoteGenerationJobRepository : Repository<StudyNoteGenerationJob>, IStudyNoteGenerationJobRepository
{
    public StudyNoteGenerationJobRepository(AppDbContext db) : base(db) { }

    public Task<StudyNoteGenerationJob?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default) =>
        Db.StudyNoteGenerationJobs
            .FirstOrDefaultAsync(j => j.Id == id, ct);

    public Task<StudyNoteGenerationJob?> GetActiveAsync(string kind, int topicId, int? userId, CancellationToken ct = default)
    {
        var normalizedKind = GenerationKind.Normalize(kind);

        var query = Db.StudyNoteGenerationJobs
            .AsNoTracking()
            .Where(j => j.Kind == normalizedKind
                && j.TopicId == topicId
                && (j.Status == StudyNoteJobStatus.Queued || j.Status == StudyNoteJobStatus.Running));

        if (userId is int uid)
            query = query.Where(j => j.RequestedByUserId == uid);

        return query
            .OrderBy(j => j.EnqueuedAtUtc)
            .FirstOrDefaultAsync(ct);
    }

    public Task<StudyNoteGenerationJob?> GetByStudentStudyNoteIdAsync(int studentStudyNoteId, CancellationToken ct = default) =>
        Db.StudyNoteGenerationJobs
            .AsNoTracking()
            .Where(j => j.StudentStudyNoteId == studentStudyNoteId)
            .OrderByDescending(j => j.EnqueuedAtUtc)
            .ThenByDescending(j => j.Id)
            .FirstOrDefaultAsync(ct);

    public Task<int> CountCreatedSinceAsync(DateTime fromUtc, CancellationToken ct = default) =>
        Db.StudyNoteGenerationJobs
            .AsNoTracking()
            .CountAsync(j => j.EnqueuedAtUtc >= fromUtc, ct);

    public async Task<PagedResult<StudyNoteGenerationJob>> GetRecentAsync(int? topicId, string? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = Db.StudyNoteGenerationJobs.AsNoTracking();

        if (topicId is int tid)
            query = query.Where(j => j.TopicId == tid);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToLowerInvariant();
            query = query.Where(j => j.Status.ToLower() == normalizedStatus);
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderByDescending(j => j.EnqueuedAtUtc)
            .ThenBy(j => j.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<StudyNoteGenerationJob>(items, page, pageSize, totalCount, totalPages);
    }
}
