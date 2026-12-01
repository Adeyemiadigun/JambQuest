namespace JamQuest.Application.Features.Attempts.Commands;

public record StartAttemptCommand(
    int UserId,
    int SubjectId,
    int? TopicId,
    int TimeLimitMinutes,
    int? QuestionCount = null,
    bool AttemptAll = false,
    bool IncludePreviouslyAttempted = true) : IRequest<StartAttemptResponse>;

public class StartAttemptCommandHandler : IRequestHandler<StartAttemptCommand, StartAttemptResponse>
{
    private readonly ISubjectRepository _subjectRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IAttemptRepository _attemptRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StartAttemptCommandHandler(
        ISubjectRepository subjectRepository,
        IQuestionRepository questionRepository,
        IAttemptRepository attemptRepository,
        IUnitOfWork unitOfWork)
    {
        _subjectRepository = subjectRepository;
        _questionRepository = questionRepository;
        _attemptRepository = attemptRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<StartAttemptResponse> Handle(StartAttemptCommand command, CancellationToken ct)
    {
        var subject = await _subjectRepository.GetByIdAsync(command.SubjectId, ct);
        if (subject is null || !subject.IsActive)
            throw new EntityNotFoundException("Subject", command.SubjectId);

        if (command.TopicId is int topicId)
        {
            var belongsToSubject = await _subjectRepository.TopicBelongsToSubjectAsync(command.SubjectId, topicId, ct);
            if (!belongsToSubject)
            {
                throw new BusinessRuleViolationException(
                    "InvalidTopic",
                    $"Topic {topicId} does not belong to subject {command.SubjectId}.");
            }
        }

        var availability = await _questionRepository.GetPoolAvailabilityAsync(command.UserId, command.SubjectId, command.TopicId, ct);
        if (availability.TotalQuestions == 0)
            throw new BusinessRuleViolationException("NoQuestionsAvailable", "No questions available for this selection.");

        if (!command.IncludePreviouslyAttempted)
        {
            if (availability.UnseenQuestions == 0)
                throw new BusinessRuleViolationException("NoUnattemptedQuestions", "No new questions remain in this scope. Enable repeat questions to start another attempt.");
        }

        var targetCount = command.AttemptAll
            ? availability.TotalQuestions
            : command.QuestionCount ?? 20;

        var selected = await _questionRepository.SelectForAttemptAsync(
            command.UserId,
            command.SubjectId,
            command.TopicId,
            command.IncludePreviouslyAttempted,
            targetCount,
            ct);

        if (selected.Count == 0)
            throw new BusinessRuleViolationException("NoQuestionsAvailable", "No questions available for this selection.");

        var attempt = new Attempt(command.UserId, command.SubjectId, command.TopicId, selected.Count, command.TimeLimitMinutes);
        await _attemptRepository.AddAsync(attempt, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        attempt.AddSelectedQuestions(selected.Select(q => q.Id));
        await _unitOfWork.CommitAsync(ct);

        return new StartAttemptResponse(attempt.Id, selected.Count, command.TimeLimitMinutes);
    }
}
