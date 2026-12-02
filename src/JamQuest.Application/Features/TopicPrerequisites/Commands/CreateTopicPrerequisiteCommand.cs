namespace JamQuest.Application.Features.TopicPrerequisites.Commands;

public record CreateTopicPrerequisiteCommand(int TopicId, int PrerequisiteTopicId, int Strength = 3)
    : IRequest<TopicPrerequisiteDto>;

public sealed class CreateTopicPrerequisiteCommandHandler
    : IRequestHandler<CreateTopicPrerequisiteCommand, TopicPrerequisiteDto>
{
    private readonly ITopicPrerequisiteRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTopicPrerequisiteCommandHandler(
        ITopicPrerequisiteRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<TopicPrerequisiteDto> Handle(CreateTopicPrerequisiteCommand command, CancellationToken ct)
    {
        if (command.TopicId == command.PrerequisiteTopicId)
            throw new BusinessRuleViolationException(
                "InvalidPrerequisiteLink",
                "A topic cannot be its own prerequisite.");

        if (!await _repository.TopicExistsAsync(command.TopicId, ct))
            throw new EntityNotFoundException("Topic", command.TopicId);

        if (!await _repository.TopicExistsAsync(command.PrerequisiteTopicId, ct))
            throw new EntityNotFoundException("Topic", command.PrerequisiteTopicId);

        if (await _repository.ExistsAsync(command.TopicId, command.PrerequisiteTopicId, ct))
            throw new ConflictException("This prerequisite link already exists.");

        if (await _repository.WouldCreateCycleAsync(command.TopicId, command.PrerequisiteTopicId, ct))
            throw new BusinessRuleViolationException(
                "InvalidPrerequisiteLink",
                "This prerequisite would create a circular dependency between topics.");

        await _repository.AddAsync(
            new TopicPrerequisite(command.TopicId, command.PrerequisiteTopicId, command.Strength),
            ct);
        await _unitOfWork.CommitAsync(ct);

        var links = await _repository.GetByTopicAsync(command.TopicId, ct);
        return links.Single(link => link.PrerequisiteTopicId == command.PrerequisiteTopicId);
    }
}
