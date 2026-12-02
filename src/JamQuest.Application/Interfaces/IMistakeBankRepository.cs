using JamQuest.Application.DTOs;
using JamQuest.Domain.Entities;

namespace JamQuest.Application.Interfaces;

public interface IMistakeBankRepository
{
    Task<List<MistakeBankEntry>> GetActiveForUserMatchingQuestionsOrModelsAsync(
        int userId,
        IReadOnlyCollection<int> questionIds,
        IReadOnlyCollection<int> questionModelIds,
        CancellationToken ct = default);
    Task<List<MistakeBankEntry>> GetActiveForUserByScopeAsync(int userId, int subjectId, int? topicId, CancellationToken ct = default);
    Task<MistakeBankEntry?> GetByUserAndQuestionAsync(int userId, int questionId, CancellationToken ct = default);
    Task<List<MistakeBankEntry>> GetByUserAndQuestionsAsync(int userId, IReadOnlyCollection<int> questionIds, CancellationToken ct = default);
    Task<PagedResult<MistakeBankItemDto>> GetByStatusAsync(int userId, string status, int page, int pageSize, CancellationToken ct = default);
    Task<MistakeBankCountsDto> GetCountsAsync(int userId, CancellationToken ct = default);
    Task AddAsync(MistakeBankEntry entry, CancellationToken ct = default);
}
