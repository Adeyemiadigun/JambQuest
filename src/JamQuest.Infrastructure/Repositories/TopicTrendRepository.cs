using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class TopicTrendRepository : ITopicTrendRepository
{
    private readonly AppDbContext _db;

    public TopicTrendRepository(AppDbContext db) => _db = db;

    public Task<List<TopicTrend>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        _db.TopicTrends
            .Include(t => t.Topic)
            .Include(t => t.Subtopic)
            .Where(t => t.SubjectId == subjectId)
            .ToListAsync(ct);

    public Task<List<TopicTrend>> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        _db.TopicTrends
            .Include(t => t.Topic)
            .Include(t => t.Subtopic)
            .Where(t => t.SubtopicId == subtopicId)
            .ToListAsync(ct);

    public Task AddRangeAsync(IEnumerable<TopicTrend> trends, CancellationToken ct = default)
    {
        _db.TopicTrends.AddRange(trends);
        return Task.CompletedTask;
    }

    public Task DeleteBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        _db.TopicTrends.Where(t => t.SubjectId == subjectId).ExecuteDeleteAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
