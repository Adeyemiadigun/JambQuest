using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class TopicTrendRepository : Repository<TopicTrend>, ITopicTrendRepository
{
    public TopicTrendRepository(AppDbContext db) : base(db) { }

    public Task<List<TopicTrend>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.TopicTrends
            .AsNoTracking()
            .Include(t => t.Topic)
            .Include(t => t.Subtopic)
            .Where(t => t.SubjectId == subjectId)
            .ToListAsync(ct);

    public Task<List<TopicTrend>> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        Db.TopicTrends
            .AsNoTracking()
            .Include(t => t.Topic)
            .Include(t => t.Subtopic)
            .Where(t => t.SubtopicId == subtopicId)
            .ToListAsync(ct);

    public Task DeleteBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.TopicTrends
            .Where(t => t.SubjectId == subjectId)
            .ExecuteDeleteAsync(ct);
}
