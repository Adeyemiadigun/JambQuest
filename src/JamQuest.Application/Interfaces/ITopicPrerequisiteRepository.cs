using JamQuest.Domain.Entities;

namespace JamQuest.Application.Interfaces;

public interface ITopicPrerequisiteRepository
{
    Task<bool> TopicExistsAsync(int topicId, CancellationToken ct = default);

    Task<TopicPrerequisite?> GetAsync(int topicId, int prerequisiteTopicId, CancellationToken ct = default);

    Task<bool> ExistsAsync(int topicId, int prerequisiteTopicId, CancellationToken ct = default);

    Task<bool> WouldCreateCycleAsync(int topicId, int prerequisiteTopicId, CancellationToken ct = default);

    Task<List<TopicPrerequisiteDto>> GetByTopicAsync(int topicId, CancellationToken ct = default);

    Task AddAsync(TopicPrerequisite link, CancellationToken ct = default);

    void Remove(TopicPrerequisite link);

    Task<List<WeakFoundationDto>> GetWeakFoundationsAsync(int userId, CancellationToken ct = default);
}
