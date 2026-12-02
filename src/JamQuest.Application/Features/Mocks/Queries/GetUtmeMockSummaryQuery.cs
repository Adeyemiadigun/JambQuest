using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Mocks.Queries;

public record GetUtmeMockSummaryQuery(int UserId, int AttemptId) : IRequest<UtmeMockSummaryDto?>;

public sealed class GetUtmeMockSummaryQueryHandler(IUtmeMockRepository repository)
    : IRequestHandler<GetUtmeMockSummaryQuery, UtmeMockSummaryDto?>
{
    public Task<UtmeMockSummaryDto?> Handle(GetUtmeMockSummaryQuery query, CancellationToken ct) =>
        repository.GetSummaryAsync(query.UserId, query.AttemptId, ct);
}
