using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Mistakes.Queries;

public record GetMistakesQuery(int UserId, string Status = "active", int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<MistakeBankItemDto>>;

public sealed class GetMistakesQueryHandler(IMistakeBankRepository repository)
    : IRequestHandler<GetMistakesQuery, PagedResult<MistakeBankItemDto>>
{
    public Task<PagedResult<MistakeBankItemDto>> Handle(GetMistakesQuery query, CancellationToken ct) =>
        repository.GetByStatusAsync(query.UserId, query.Status, query.Page, query.PageSize, ct);
}
