using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class TopicMasteryRepository : Repository<TopicMastery>, ITopicMasteryRepository
{
    public TopicMasteryRepository(AppDbContext db) : base(db) { }

    public Task<TopicMastery?> GetByUserAndTopicAsync(int userId, int topicId, CancellationToken ct = default) =>
        Db.TopicMasteries
            .Include(m => m.Topic)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.TopicId == topicId, ct);

    public Task<List<TopicMastery>> GetByUserAndTopicsAsync(
        int userId,
        IReadOnlyCollection<int> topicIds,
        CancellationToken ct = default) =>
        Db.TopicMasteries
            .Include(m => m.Topic)
            .Where(m => m.UserId == userId && topicIds.Contains(m.TopicId))
            .ToListAsync(ct);

    public Task<List<TopicMastery>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.TopicMasteries
            .AsNoTracking()
            .Include(m => m.Topic)
            .Where(m => m.UserId == userId)
            .ToListAsync(ct);
}