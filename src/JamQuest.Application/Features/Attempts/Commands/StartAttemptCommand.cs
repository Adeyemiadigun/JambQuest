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
    private readonly int _defaultQuestionCount;

    public StartAttemptCommandHandler(
        ISubjectRepository subjectRepository,
        IQuestionRepository questionRepository,
        IAttemptRepository attemptRepository,
        IUnitOfWork unitOfWork,
        IPracticeSettings? practiceSettings = null)
    {
        _subjectRepository = subjectRepository;
        _questionRepository = questionRepository;
        _attemptRepository = attemptRepository;
        _unitOfWork = unitOfWork;
        _defaultQuestionCount = practiceSettings?.DefaultQuestionCount ?? 20;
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
            : command.QuestionCount ?? _defaultQuestionCount;

        var selectedIds = await _questionRepository.SelectIdsForAttemptAsync(
            command.UserId,
            command.SubjectId,
            command.TopicId,
            command.IncludePreviouslyAttempted,
            targetCount,
            ct);

        if (selectedIds.Count == 0)
            throw new BusinessRuleViolationException("NoQuestionsAvailable", "No questions available for this selection.");

        var attempt = await _unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var newAttempt = new Attempt(command.UserId, command.SubjectId, command.TopicId, selectedIds.Count, command.TimeLimitMinutes);
            await _attemptRepository.AddAsync(newAttempt, token);
            await _unitOfWork.SaveChangesAsync(token);
            newAttempt.AddSelectedQuestions(selectedIds);
            await _unitOfWork.SaveChangesAsync(token);
            return newAttempt;
        }, ct);

        return new StartAttemptResponse(attempt.Id, selectedIds.Count, command.TimeLimitMinutes);
    }
}
