namespace JamQuest.Application.Features.Attempts.Commands;

public record TagAnswerErrorCommand(int UserId, int AttemptId, int QuestionId, string Category)
    : IRequest<AnswerErrorTagDto>;

public sealed class TagAnswerErrorCommandHandler : IRequestHandler<TagAnswerErrorCommand, AnswerErrorTagDto>
{
    private readonly IAttemptRepository _attemptRepository;
    private readonly IAttemptErrorTagRepository _errorTagRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TagAnswerErrorCommandHandler(
        IAttemptRepository attemptRepository,
        IAttemptErrorTagRepository errorTagRepository,
        IUnitOfWork unitOfWork)
    {
        _attemptRepository = attemptRepository;
        _errorTagRepository = errorTagRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<AnswerErrorTagDto> Handle(TagAnswerErrorCommand command, CancellationToken ct)
    {
        if (!AnswerErrorCategory.IsValid(command.Category))
            throw new BusinessRuleViolationException(
                "InvalidErrorCategory",
                "Use forgot_formula, unit_conversion_arithmetic, misread_question, or did_not_understand_concept.");

        var attempt = await _attemptRepository.GetByIdAsync(command.AttemptId, ct)
            ?? throw new EntityNotFoundException("Attempt", command.AttemptId);

        if (attempt.UserId != command.UserId)
            throw new ForbiddenException("You do not own this attempt.");

        if (!attempt.IsCompleted)
            throw new BusinessRuleViolationException(
                "AttemptNotSubmitted",
                "Only submitted attempts can have missed answers tagged.");

        var answer = attempt.Answers.FirstOrDefault(a => a.QuestionId == command.QuestionId);
        if (answer is null)
            throw new EntityNotFoundException("AttemptAnswer", command.QuestionId);

        if (answer.IsCorrect)
            throw new BusinessRuleViolationException(
                "CannotTagCorrectAnswer",
                "Only missed answers can be tagged.");

        var utcNow = DateTime.UtcNow;
        var tag = await _errorTagRepository.GetAsync(answer.Id, command.UserId, ct);
        if (tag is null)
        {
            tag = new AttemptAnswerErrorTag(answer.Id, command.UserId, command.Category, utcNow);
            await _errorTagRepository.AddAsync(tag, ct);
        }
        else
        {
            tag.UpdateCategory(command.Category, utcNow);
        }

        await _unitOfWork.CommitAsync(ct);

        return new AnswerErrorTagDto(attempt.Id, command.QuestionId, tag.Category, tag.TaggedAt);
    }
}
