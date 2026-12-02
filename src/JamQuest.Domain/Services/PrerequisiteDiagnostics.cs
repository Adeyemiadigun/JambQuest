namespace JamQuest.Domain.Services;

public readonly record struct PrerequisiteLink(int TopicId, int PrerequisiteTopicId, int Strength);

public readonly record struct WeakFoundation(
    int TopicId,
    int PrerequisiteTopicId,
    int Strength,
    int TopicScore,
    int PrerequisiteScore);

/// <summary>
/// A topic only needs prerequisite remediation when both the dependent topic and
/// its foundation are weak, so diagnostics never blame a prerequisite the student
/// has already mastered. Results are ranked by strength, then weakest foundation.
/// </summary>
public static class PrerequisiteDiagnostics
{
    public const int MasteryThreshold = 60;

    public static List<WeakFoundation> Rank(
        IEnumerable<(int TopicId, int BestScore)> masteries,
        IEnumerable<PrerequisiteLink> links)
    {
        var scores = masteries
            .GroupBy(m => m.TopicId)
            .ToDictionary(g => g.Key, g => g.Max(m => m.BestScore));

        return links
            .Where(link => scores.TryGetValue(link.TopicId, out var topicScore)
                && topicScore < MasteryThreshold
                && scores.GetValueOrDefault(link.PrerequisiteTopicId) < MasteryThreshold)
            .Select(link => new WeakFoundation(
                link.TopicId,
                link.PrerequisiteTopicId,
                link.Strength,
                scores[link.TopicId],
                scores.GetValueOrDefault(link.PrerequisiteTopicId)))
            .OrderByDescending(w => w.Strength)
            .ThenBy(w => w.PrerequisiteScore)
            .ThenBy(w => w.TopicId)
            .ThenBy(w => w.PrerequisiteTopicId)
            .ToList();
    }
}
