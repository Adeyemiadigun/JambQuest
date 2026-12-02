using JamQuest.Domain.Entities;

namespace JamQuest.Application.Interfaces;

public interface IAttemptErrorTagRepository
{
    Task<AttemptAnswerErrorTag?> GetAsync(int attemptAnswerId, int userId, CancellationToken ct = default);

    Task AddAsync(AttemptAnswerErrorTag tag, CancellationToken ct = default);

    Task<ErrorTaxonomyDto> GetCategoryBreakdownAsync(int userId, CancellationToken ct = default);
}
