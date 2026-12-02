namespace JamQuest.Domain.Services;

public readonly record struct WeightedPool<T>(int TopicId, double Weight, IReadOnlyList<T> Items);

/// <summary>
/// Picks questions topic-by-topic using recurrence weights so high-yield topics
/// appear more often without letting one topic fill a whole subject paper.
/// Supplying the same seed and the same ordered pools yields the same selection.
/// </summary>
public static class RecurrenceWeightedSampler
{
    public const double MinimumWeight = 0.01;

    public static List<T> Sample<T>(IEnumerable<WeightedPool<T>> pools, int count, Random random)
    {
        ArgumentNullException.ThrowIfNull(pools);
        ArgumentNullException.ThrowIfNull(random);
        if (count <= 0) return [];

        var remaining = pools
            .Select(p => new Pool<T>(p.TopicId, Math.Max(p.Weight, MinimumWeight), [.. p.Items]))
            .ToList();
        var pickedByTopic = remaining.ToDictionary(p => p.TopicId, _ => 0);
        var selection = new List<T>(count);

        for (var index = 0; index < count; index++)
        {
            var eligible = remaining.Where(p => p.Items.Count > 0).ToList();
            if (eligible.Count == 0) break;

            // Keep the paper representative: a topic may not take every slot while
            // other topics still have questions available.
            if (eligible.Count > 1)
            {
                var withoutDominant = eligible
                    .Where(p => pickedByTopic.GetValueOrDefault(p.TopicId) < count - 1)
                    .ToList();
                if (withoutDominant.Count > 0)
                    eligible = withoutDominant;
            }

            var chosen = PickWeighted(eligible, random);
            var question = chosen.Items[0];
            chosen.Items.RemoveAt(0);
            pickedByTopic[chosen.TopicId] = pickedByTopic.GetValueOrDefault(chosen.TopicId) + 1;
            selection.Add(question);
        }

        return selection;
    }

    private static Pool<T> PickWeighted<T>(List<Pool<T>> eligible, Random random)
    {
        var totalWeight = eligible.Sum(p => p.Weight);
        var roll = random.NextDouble() * totalWeight;

        foreach (var pool in eligible)
        {
            roll -= pool.Weight;
            if (roll <= 0) return pool;
        }

        return eligible[^1];
    }

    private sealed class Pool<T>(int topicId, double weight, List<T> items)
    {
        public int TopicId { get; } = topicId;
        public double Weight { get; } = weight;
        public List<T> Items { get; } = items;
    }
}
