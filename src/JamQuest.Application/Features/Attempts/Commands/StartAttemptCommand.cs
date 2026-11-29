namespace JamQuest.Application.Features.Attempts.Commands;

public record StartAttemptCommand(int UserId, int SubjectId, int? SubtopicId, int TimeLimitMinutes) : IRequest<StartAttemptResponse>;

public class StartAttemptCommandHandler : IRequestHandler<StartAttemptCommand, StartAttemptResponse>
{
    private readonly IQuestionRepository _questionRepository;
    private readonly IAttemptRepository _attemptRepository;

    public StartAttemptCommandHandler(IQuestionRepository questionRepository, IAttemptRepository attemptRepository)
    {
        _questionRepository = questionRepository;
        _attemptRepository = attemptRepository;
    }

    public async Task<StartAttemptResponse> Handle(StartAttemptCommand command, CancellationToken ct)
    {
        var questions = command.SubtopicId is int sid
            ? await _questionRepository.GetBySubtopicIdAsync(sid, ct)
            : await _questionRepository.GetBySubjectIdAsync(command.SubjectId, ct);

        if (questions.Count == 0)
            throw new BusinessRuleViolationException("NoQuestionsAvailable", "No questions available for this selection.");

        var attempt = new Attempt(command.UserId, command.SubjectId, command.SubtopicId, questions.Count, command.TimeLimitMinutes);
        await _attemptRepository.AddAsync(attempt, ct);
        await _attemptRepository.SaveChangesAsync(ct);

        return new StartAttemptResponse(attempt.Id, questions.Count, command.TimeLimitMinutes);
    }
}
