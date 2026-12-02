namespace JamQuest.Application.Interfaces;

public interface IQuestionRepository
{
    Task<List<Question>> GetByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task<List<(string ExamReference, string QuestionText)>> GetIdentitiesByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task<PagedResult<QuestionDto>> GetPagedByTopicIdAsync(int topicId, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task<int> CountBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<Dictionary<int, int>> GetCountsByTopicsAsync(IReadOnlyCollection<int> topicIds, CancellationToken ct = default);
    Task<List<Question>> GetByIdsForAttemptAsync(int subjectId, int? topicId, IReadOnlyCollection<int> questionIds, CancellationToken ct = default);
    Task<List<Question>> GetByIdsForMockAttemptAsync(IReadOnlyCollection<int> questionIds, CancellationToken ct = default);
    Task<Question?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<AdminQuestionSummaryDto>> SearchForAdminAsync(
        string? examReference,
        string? searchText,
        int limit,
        CancellationToken ct = default);
    Task<List<Question>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<List<Question>> GetSiblingsByModelIdsAsync(int subjectId, int? topicId, IReadOnlyCollection<int> modelIds, CancellationToken ct = default);
    Task<Dictionary<int, List<int>>> GetIdsByTopicIdsAsync(IReadOnlyCollection<int> topicIds, CancellationToken ct = default);
    Task<QuestionPoolAvailabilityDto> GetPoolAvailabilityAsync(int userId, int subjectId, int? topicId, CancellationToken ct = default);
    Task<List<Question>> SelectForAttemptAsync(int userId, int subjectId, int? topicId, bool includePreviouslyAttempted, int count, CancellationToken ct = default);
    Task<List<int>> SelectIdsForAttemptAsync(int userId, int subjectId, int? topicId, bool includePreviouslyAttempted, int count, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<Question> questions, CancellationToken ct = default);
}