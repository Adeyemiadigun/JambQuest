using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class StudentStudyNoteRepository : Repository<StudentStudyNote>, IStudentStudyNoteRepository
{
    public StudentStudyNoteRepository(AppDbContext db) : base(db) { }

    public Task<StudentStudyNote?> GetTrackedByIdAsync(int id, CancellationToken ct = default) =>
        Db.StudentStudyNotes
            .FirstOrDefaultAsync(n => n.Id == id, ct);

    public Task<StudentStudyNote?> GetByIdAsync(int id, int userId, CancellationToken ct = default) =>
        Db.StudentStudyNotes
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);

    public async Task<PagedResult<StudentStudyNote>> GetMineAsync(int userId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Topic/Subject are included for the revision-library composition,
        // which needs their names without an extra round trip per note.
        var query = Db.StudentStudyNotes
            .AsNoTracking()
            .Include(n => n.Topic)
            .ThenInclude(t => t.Subject)
            .Where(n => n.UserId == userId);

        var totalCount = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<StudentStudyNote>(items, page, pageSize, totalCount, totalPages);
    }

    public Task<StudentStudyNote?> GetLatestForTopicAsync(int userId, int topicId, CancellationToken ct = default) =>
        Db.StudentStudyNotes
            .AsNoTracking()
            .Where(n => n.UserId == userId && n.TopicId == topicId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .ThenByDescending(n => n.Id)
            .FirstOrDefaultAsync(ct);

    public Task<int> CountCreatedSinceAsync(int userId, DateTime fromUtc, CancellationToken ct = default) =>
        Db.StudentStudyNotes
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && n.CreatedAtUtc >= fromUtc, ct);
}
