namespace JamQuest.Application.Interfaces;

public interface IStudentTopicInsightRepository
{
    Task<StudentTopicInsight?> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default);
    Task<List<StudentTopicInsight>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task AddAsync(StudentTopicInsight insight, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
