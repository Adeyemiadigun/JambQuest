namespace JamQuest.Application.Features.TopicPrerequisites.Commands;

public record DeleteTopicPrerequisiteCommand(int TopicId, int PrerequisiteTopicId) : IRequest<bool>;

public sealed class DeleteTopicPrerequisiteCommandHandler
    : IRequestHandler<DeleteTopicPrerequisiteCommand, bool>
{
    private readonly ITopicPrerequisiteRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTopicPrerequisiteCommandHandler(
        ITopicPrerequisiteRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteTopicPrerequisiteCommand command, CancellationToken ct)
    {
        var link = await _repository.GetAsync(command.TopicId, command.PrerequisiteTopicId, ct);
        if (link is null)
            throw new EntityNotFoundException(
                "TopicPrerequisite",
                $"{command.TopicId}->{command.PrerequisiteTopicId}");

        _repository.Remove(link);
        await _unitOfWork.CommitAsync(ct);
        return true;
    }
}
