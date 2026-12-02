using JamQuest.Application.Features.Attempts.Commands;

namespace JamQuest.Application.Features.Attempts.Queries;

public record GetErrorTaxonomyQuery(int UserId) : IRequest<ErrorTaxonomyDto>;

public sealed class GetErrorTaxonomyQueryHandler : IRequestHandler<GetErrorTaxonomyQuery, ErrorTaxonomyDto>
{
    private readonly IAttemptErrorTagRepository _repository;

    public GetErrorTaxonomyQueryHandler(IAttemptErrorTagRepository repository) => _repository = repository;

    public Task<ErrorTaxonomyDto> Handle(GetErrorTaxonomyQuery query, CancellationToken ct) =>
        _repository.GetCategoryBreakdownAsync(query.UserId, ct);
}
