using JamQuest.Application.DTOs;
using JamQuest.Domain.Entities;

namespace JamQuest.Application.Interfaces;

public interface IMistakeBankRepository
{
    Task<List<MistakeBankEntry>> GetActiveForUserAsync(int userId, CancellationToken ct = default);
    Task<MistakeBankEntry?> GetByUserAndQuestionAsync(int userId, int questionId, CancellationToken ct = default);
    Task<PagedResult<MistakeBankItemDto>> GetByStatusAsync(int userId, string status, int page, int pageSize, CancellationToken ct = default);
    Task<MistakeBankCountsDto> GetCountsAsync(int userId, CancellationToken ct = default);
    Task AddAsync(MistakeBankEntry entry, CancellationToken ct = default);
}
