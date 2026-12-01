namespace JamQuest.Application.Interfaces;

public interface IQuestionRepository
{
    Task<List<Question>> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default);
    Task<List<(string ExamReference, string QuestionText)>> GetIdentitiesBySubtopicIdAsync(int subtopicId, CancellationToken ct = default);
    Task<PagedResult<QuestionDto>> GetPagedBySubtopicIdAsync(int subtopicId, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountBySubtopicIdAsync(int subtopicId, CancellationToken ct = default);
    Task<int> CountBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<Dictionary<int, int>> GetCountsBySubtopicsAsync(IReadOnlyCollection<int> subtopicIds, CancellationToken ct = default);
    Task<List<Question>> GetByIdsForAttemptAsync(int subjectId, int? subtopicId, IReadOnlyCollection<int> questionIds, CancellationToken ct = default);
    Task<Question?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<AdminQuestionSummaryDto>> SearchForAdminAsync(
        string? examReference,
        string? searchText,
        int limit,
        CancellationToken ct = default);
    Task<List<Question>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<List<Question>> GetByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<Question> questions, CancellationToken ct = default);
}
