namespace JamQuest.Application.Interfaces;

public interface IQuestionRepository
{
    Task<List<Question>> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default);
    Task<Question?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<Question>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<List<Question>> GetByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<Question> questions, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
