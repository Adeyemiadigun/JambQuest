namespace JamQuest.Application.Features.Questions.Commands;

public record DetachQuestionImageCommand(int QuestionId) : IRequest;

public class DetachQuestionImageCommandHandler : IRequestHandler<DetachQuestionImageCommand>
{
    private readonly IQuestionRepository _questionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DetachQuestionImageCommandHandler(
        IQuestionRepository questionRepository,
        IUnitOfWork unitOfWork)
    {
        _questionRepository = questionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DetachQuestionImageCommand command, CancellationToken ct)
    {
        var question = await _questionRepository.GetByIdAsync(command.QuestionId, ct);
        if (question is null)
            throw new EntityNotFoundException("Question", command.QuestionId);

        if (question.ImageUrl is null) return;

        question.RemoveImage();
        await _unitOfWork.CommitAsync(ct);
    }
}
