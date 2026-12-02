using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class TopicPrerequisiteRepository : Repository<TopicPrerequisite>, ITopicPrerequisiteRepository
{
    public TopicPrerequisiteRepository(AppDbContext db) : base(db) { }

    public Task<bool> TopicExistsAsync(int topicId, CancellationToken ct = default) =>
        Db.Topics.AsNoTracking().AnyAsync(t => t.Id == topicId, ct);

    public Task<TopicPrerequisite?> GetAsync(int topicId, int prerequisiteTopicId, CancellationToken ct = default) =>
        Db.TopicPrerequisites
            .Include(p => p.Topic)
            .Include(p => p.PrerequisiteTopic)
            .FirstOrDefaultAsync(
                p => p.TopicId == topicId && p.PrerequisiteTopicId == prerequisiteTopicId,
                ct);

    public Task<bool> ExistsAsync(int topicId, int prerequisiteTopicId, CancellationToken ct = default) =>
        Db.TopicPrerequisites
            .AsNoTracking()
            .AnyAsync(p => p.TopicId == topicId && p.PrerequisiteTopicId == prerequisiteTopicId, ct);

    public async Task<bool> WouldCreateCycleAsync(int topicId, int prerequisiteTopicId, CancellationToken ct = default)
    {
        if (topicId == prerequisiteTopicId) return true;

        var edges = await Db.TopicPrerequisites
            .AsNoTracking()
            .Select(p => new { p.TopicId, p.PrerequisiteTopicId })
            .ToListAsync(ct);
        var byTopic = edges
            .GroupBy(e => e.TopicId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.PrerequisiteTopicId).ToList());

        // Adding topic -> prerequisite is cyclic when the dependency already reaches topic.
        var visited = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(prerequisiteTopicId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == topicId) return true;
            if (!visited.Add(current)) continue;
            if (!byTopic.TryGetValue(current, out var next)) continue;

            foreach (var dependency in next)
                queue.Enqueue(dependency);
        }

        return false;
    }

    public Task<List<TopicPrerequisiteDto>> GetByTopicAsync(int topicId, CancellationToken ct = default) =>
        Db.TopicPrerequisites
            .AsNoTracking()
            .Where(p => p.TopicId == topicId)
            .OrderByDescending(p => p.Strength)
            .ThenBy(p => p.PrerequisiteTopic.Name)
            .Select(p => new TopicPrerequisiteDto(
                p.TopicId,
                p.Topic.Name,
                p.PrerequisiteTopicId,
                p.PrerequisiteTopic.Name,
                p.Strength))
            .ToListAsync(ct);

    public override Task AddAsync(TopicPrerequisite link, CancellationToken ct = default)
    {
        Db.TopicPrerequisites.Add(link);
        return Task.CompletedTask;
    }

    public void Remove(TopicPrerequisite link) => Db.TopicPrerequisites.Remove(link);

    public async Task<List<WeakFoundationDto>> GetWeakFoundationsAsync(int userId, CancellationToken ct = default)
    {
        var masteries = await Db.TopicMasteries
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .Select(m => new { m.TopicId, m.BestScore })
            .ToListAsync(ct);

        var links = await Db.TopicPrerequisites
            .AsNoTracking()
            .Include(p => p.Topic)
            .Include(p => p.PrerequisiteTopic)
            .ToListAsync(ct);

        var ranked = PrerequisiteDiagnostics.Rank(
            masteries.Select(m => (m.TopicId, m.BestScore)),
            links.Select(p => new PrerequisiteLink(p.TopicId, p.PrerequisiteTopicId, p.Strength)));

        var linksById = links.ToDictionary(p => (p.TopicId, p.PrerequisiteTopicId));

        return ranked
            .Select(w =>
            {
                var link = linksById[(w.TopicId, w.PrerequisiteTopicId)];
                return new WeakFoundationDto(
                    w.TopicId,
                    link.Topic.Name,
                    w.TopicScore,
                    w.PrerequisiteTopicId,
                    link.PrerequisiteTopic.Name,
                    w.PrerequisiteScore,
                    w.Strength,
                    $"You scored {w.TopicScore}% on {link.Topic.Name}; strengthen {link.PrerequisiteTopic.Name} first ({w.PrerequisiteScore}% mastery).");
            })
            .ToList();
    }
}
