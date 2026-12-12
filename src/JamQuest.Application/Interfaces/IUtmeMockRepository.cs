using JamQuest.Application.DTOs;
using JamQuest.Domain.Entities;

namespace JamQuest.Application.Interfaces;

/// <summary>
/// How many questions one subject will contribute to a mock. The count is the
/// subject's nominal share capped by the distinct questions the bank actually
/// holds, so a short bank yields a shorter section rather than a failed start.
/// </summary>
public sealed record MockSubjectPlan(int SubjectId, int PlannedQuestions);

public sealed record MockQuestionSelection(
    List<Question> Questions,
    List<MockSubjectPlan> Plans)
{
    public int TotalQuestions => Questions.Count;
}

public interface IUtmeMockRepository
{
    Task<MockQuestionSelection> SelectWeightedMockQuestionsAsync(
        IReadOnlyCollection<int> subjectIds,
        int? seed,
        CancellationToken ct = default);

    Task AddSummaryAsync(UtmeMockSummary summary, CancellationToken ct = default);
    Task<UtmeMockSummaryDto> CompleteSummaryAsync(
        int attemptId,
        int userId,
        double projectedScore,
        double? first30Accuracy,
        double? last30Accuracy,
        int timedAnswerCount,
        string subjectBreakdownJson,
        CancellationToken ct = default);
    Task<UtmeMockSummaryDto?> GetSummaryAsync(int userId, int attemptId, CancellationToken ct = default);
    Task<PagedResult<UtmeMockSummaryDto>> GetHistoryAsync(int userId, int page, int pageSize, CancellationToken ct = default);
}
