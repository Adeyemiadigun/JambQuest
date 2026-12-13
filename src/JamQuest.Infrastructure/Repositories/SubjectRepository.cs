using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class SubjectRepository : Repository<Subject>, ISubjectRepository
{
    public SubjectRepository(AppDbContext db) : base(db) { }

    public Task<List<Subject>> GetByIdsAsync(IReadOnlyCollection<int> subjectIds, CancellationToken ct = default) =>
        Db.Subjects
            .AsNoTracking()
            .Where(s => s.IsActive && subjectIds.Contains(s.Id))
            .Include(s => s.Topics)
            .ToListAsync(ct);

    public Task<List<Subject>> GetAllActiveAsync(CancellationToken ct = default) =>
        Db.Subjects
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.OrderIndex)
            .Include(s => s.Topics)
            .AsSplitQuery()
            .ToListAsync(ct);

    public Task<List<SubjectDto>> GetActiveSyllabusAsync(CancellationToken ct = default) =>
        Db.Subjects
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.OrderIndex)
            .Select(s => new SubjectDto(
                s.Id,
                s.Name,
                s.Code,
                s.OrderIndex,
                s.Topics.Sum(t => t.Questions.Count),
                s.Topics
                    .OrderBy(t => t.OrderIndex)
                    .Select(t => new TopicDto(
                        t.Id,
                        t.Name,
                        t.OrderIndex,
                        t.Questions.Count,
                        false))
                    .ToList()))
            .ToListAsync(ct);

    public Task<Subject?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        Db.Subjects
            .Include(s => s.Topics)
            .FirstOrDefaultAsync(s => s.Code == code, ct);

    public Task<bool> TopicBelongsToSubjectAsync(int subjectId, int topicId, CancellationToken ct = default) =>
        Db.Topics
            .AsNoTracking()
            .AnyAsync(t => t.Id == topicId && t.SubjectId == subjectId, ct);

    public async Task<int> GetNextOrderIndexAsync(CancellationToken ct = default)
    {
        var max = await Db.Subjects
            .AsNoTracking()
            .Select(s => (int?)s.OrderIndex)
            .MaxAsync(ct);
        return (max ?? 0) + 1;
    }
}