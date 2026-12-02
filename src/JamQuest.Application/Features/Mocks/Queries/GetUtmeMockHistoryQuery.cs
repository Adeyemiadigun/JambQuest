using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Mocks.Queries;

public record GetUtmeMockHistoryQuery(int UserId, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<UtmeMockSummaryDto>>;

public sealed class GetUtmeMockHistoryQueryHandler(IUtmeMockRepository repository)
    : IRequestHandler<GetUtmeMockHistoryQuery, PagedResult<UtmeMockSummaryDto>>
{
    public Task<PagedResult<UtmeMockSummaryDto>> Handle(GetUtmeMockHistoryQuery query, CancellationToken ct) =>
        repository.GetHistoryAsync(query.UserId, query.Page, query.PageSize, ct);
}
