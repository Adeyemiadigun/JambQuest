namespace JamQuest.Application.Interfaces;

public interface IStudentTopicInsightRepository
{
    Task<StudentTopicInsight?> GetByUserAndTopicAsync(int userId, int topicId, CancellationToken ct = default);
    Task<List<StudentTopicInsight>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task AddAsync(StudentTopicInsight insight, CancellationToken ct = default);
}