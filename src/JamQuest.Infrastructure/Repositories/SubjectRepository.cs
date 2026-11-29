using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class SubjectRepository : Repository<Subject>, ISubjectRepository
{
    public SubjectRepository(AppDbContext db) : base(db) { }

    public Task<List<Subject>> GetAllActiveAsync(CancellationToken ct = default) =>
        Db.Subjects
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.OrderIndex)
            .Include(s => s.Topics)
            .ThenInclude(t => t.Subtopics)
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
                s.Topics
                    .OrderBy(t => t.OrderIndex)
                    .Select(t => new TopicDto(
                        t.Id,
                        t.Name,
                        t.OrderIndex,
                        t.Subtopics
                            .OrderBy(st => st.OrderIndex)
                            .Select(st => new SubtopicDto(
                                st.Id,
                                st.Name,
                                st.OrderIndex,
                                st.Questions.Count))
                            .ToList()))
                    .ToList()))
            .ToListAsync(ct);

    public Task<Subject?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        Db.Subjects
            .Include(s => s.Topics)
            .ThenInclude(t => t.Subtopics)
            .FirstOrDefaultAsync(s => s.Code == code, ct);

    public Task<bool> SubtopicBelongsToSubjectAsync(int subjectId, int subtopicId, CancellationToken ct = default) =>
        Db.Subtopics
            .AsNoTracking()
            .AnyAsync(st => st.Id == subtopicId && st.Topic.SubjectId == subjectId, ct);

    public async Task<int> GetNextOrderIndexAsync(CancellationToken ct = default)
    {
        var max = await Db.Subjects
            .AsNoTracking()
            .Select(s => (int?)s.OrderIndex)
            .MaxAsync(ct);
        return (max ?? 0) + 1;
    }
}
