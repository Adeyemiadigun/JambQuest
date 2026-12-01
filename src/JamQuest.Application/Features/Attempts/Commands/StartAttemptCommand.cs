namespace JamQuest.Application.Features.Attempts.Commands;

public record StartAttemptCommand(int UserId, int SubjectId, int? TopicId, int TimeLimitMinutes, int? QuestionCount = null) : IRequest<StartAttemptResponse>;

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

        var availableQuestions = command.TopicId is int tid
            ? await _questionRepository.CountByTopicIdAsync(tid, ct)
            : await _questionRepository.CountBySubjectIdAsync(command.SubjectId, ct);

        if (availableQuestions == 0)
            throw new BusinessRuleViolationException("NoQuestionsAvailable", "No questions available for this selection.");

        var totalQuestions = command.QuestionCount.HasValue
            ? Math.Min(command.QuestionCount.Value, availableQuestions)
            : availableQuestions;

        var attempt = new Attempt(command.UserId, command.SubjectId, command.TopicId, totalQuestions, command.TimeLimitMinutes);
        await _attemptRepository.AddAsync(attempt, ct);
        await _unitOfWork.CommitAsync(ct);

        return new StartAttemptResponse(attempt.Id, totalQuestions, command.TimeLimitMinutes);
    }
}
