namespace JamQuest.Application.Interfaces;

public interface ITopicTrendRepository
{
    Task<List<TopicTrend>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<List<TopicTrend>> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<TopicTrend> trends, CancellationToken ct = default);
    Task DeleteBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
