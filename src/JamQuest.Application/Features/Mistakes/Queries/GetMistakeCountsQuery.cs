using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Mistakes.Queries;

public record GetMistakeCountsQuery(int UserId) : IRequest<MistakeBankCountsDto>;

public sealed class GetMistakeCountsQueryHandler(IMistakeBankRepository repository)
    : IRequestHandler<GetMistakeCountsQuery, MistakeBankCountsDto>
{
    public Task<MistakeBankCountsDto> Handle(GetMistakeCountsQuery query, CancellationToken ct) =>
        repository.GetCountsAsync(query.UserId, ct);
}
