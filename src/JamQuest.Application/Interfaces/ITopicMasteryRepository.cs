namespace JamQuest.Application.Interfaces;

public interface ITopicMasteryRepository
{
    Task<TopicMastery?> GetByUserAndTopicAsync(int userId, int topicId, CancellationToken ct = default);
    Task<List<TopicMastery>> GetByUserAndTopicsAsync(int userId, IReadOnlyCollection<int> topicIds, CancellationToken ct = default);
    Task<List<TopicMastery>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task AddAsync(TopicMastery mastery, CancellationToken ct = default);
}