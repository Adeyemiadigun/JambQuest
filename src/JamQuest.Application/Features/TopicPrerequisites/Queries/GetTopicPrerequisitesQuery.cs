namespace JamQuest.Application.Features.TopicPrerequisites.Queries;

public record GetTopicPrerequisitesQuery(int TopicId) : IRequest<List<TopicPrerequisiteDto>>;

public sealed class GetTopicPrerequisitesQueryHandler
    : IRequestHandler<GetTopicPrerequisitesQuery, List<TopicPrerequisiteDto>>
{
    private readonly ITopicPrerequisiteRepository _repository;

    public GetTopicPrerequisitesQueryHandler(ITopicPrerequisiteRepository repository) =>
        _repository = repository;

    public async Task<List<TopicPrerequisiteDto>> Handle(GetTopicPrerequisitesQuery query, CancellationToken ct)
    {
        if (!await _repository.TopicExistsAsync(query.TopicId, ct))
            throw new EntityNotFoundException("Topic", query.TopicId);

        return await _repository.GetByTopicAsync(query.TopicId, ct);
    }
}
