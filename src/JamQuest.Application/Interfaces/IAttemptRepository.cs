namespace JamQuest.Application.Interfaces;

public interface IAttemptRepository
{
    Task<Attempt?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Attempt?> GetByIdReadOnlyAsync(int id, CancellationToken ct = default);
    Task<int?> GetOwnerIdAsync(int id, CancellationToken ct = default);
    Task<List<Attempt>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<(int TotalAttempts, double AverageScore)> GetUserDashboardStatsAsync(int userId, CancellationToken ct = default);
    Task<List<Attempt>> GetByUserAndTopicAsync(int userId, int topicId, CancellationToken ct = default);
    Task AddAsync(Attempt attempt, CancellationToken ct = default);
    Task<PagedResult<QuestionDto>> GetAssignedQuestionsAsync(int attemptId, int page, int pageSize, CancellationToken ct = default);
    Task<MetricsDto> GetStudentMetricsAsync(int userId, int? subjectId, int? topicId, CancellationToken ct = default);
    Task<PagedResult<AttemptHistoryItemDto>> GetHistoryAsync(int userId, int? subjectId, int? topicId, int page, int pageSize, CancellationToken ct = default);

    Task<List<ScoreTrendDto>> GetScoreTrendAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        string outcome,
        CancellationToken ct = default);

    Task<List<AttemptVolumeDto>> GetAttemptVolumeAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        CancellationToken ct = default);

    Task<List<AccuracyTrendDto>> GetAccuracyTrendAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        CancellationToken ct = default);

    Task<List<StudyTimeDto>> GetStudyTimeAsync(
        int userId,
        int? subjectId,
        int? topicId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        string attemptType,
        CancellationToken ct = default);

    Task<List<MasteryByTopicDto>> GetMasteryByTopicAsync(
        int userId,
        int? subjectId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default);
}