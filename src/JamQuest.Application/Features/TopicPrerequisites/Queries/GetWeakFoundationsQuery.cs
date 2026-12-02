namespace JamQuest.Application.Features.TopicPrerequisites.Queries;

public record GetWeakFoundationsQuery(int UserId) : IRequest<List<WeakFoundationDto>>;

public sealed class GetWeakFoundationsQueryHandler
    : IRequestHandler<GetWeakFoundationsQuery, List<WeakFoundationDto>>
{
    private readonly ITopicPrerequisiteRepository _repository;

    public GetWeakFoundationsQueryHandler(ITopicPrerequisiteRepository repository) =>
        _repository = repository;

    public Task<List<WeakFoundationDto>> Handle(GetWeakFoundationsQuery query, CancellationToken ct) =>
        _repository.GetWeakFoundationsAsync(query.UserId, ct);
}
