using JamQuest.Application.DTOs;
using JamQuest.Domain.Entities;

namespace JamQuest.Application.Interfaces;

public interface IUtmeMockRepository
{
    Task<List<Question>> SelectWeightedMockQuestionsAsync(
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
