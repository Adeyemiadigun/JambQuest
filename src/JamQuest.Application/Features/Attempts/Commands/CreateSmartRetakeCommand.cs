using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Attempts.Commands;

public record CreateSmartRetakeCommand(
    int UserId,
    int SourceAttemptId,
    int SubjectId,
    int? TopicId,
    int QuestionCount,
    int TimeLimitMinutes) : IRequest<SmartRetakeResponse>;

public sealed class CreateSmartRetakeCommandHandler(
    IAttemptRepository attemptRepository,
    ISubjectRepository subjectRepository,
    IMistakeBankRepository mistakeBankRepository,
    IQuestionRepository questionRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateSmartRetakeCommand, SmartRetakeResponse>
{
    public async Task<SmartRetakeResponse> Handle(CreateSmartRetakeCommand command, CancellationToken ct)
    {
        if (command.QuestionCount is < 5 or > 40)
            throw new BusinessRuleViolationException("InvalidQuestionCount", "Question count must be between 5 and 40.");
        if (command.TimeLimitMinutes is < 1 or > 240)
            throw new BusinessRuleViolationException("InvalidTimeLimit", "Time limit must be between 1 and 240 minutes.");

        var source = await attemptRepository.GetByIdReadOnlyAsync(command.SourceAttemptId, ct)
            ?? throw new EntityNotFoundException("Attempt", command.SourceAttemptId);
        if (source.UserId != command.UserId)
            throw new ForbiddenException("You do not own this attempt.");
        if (!source.IsCompleted)
            throw new BusinessRuleViolationException("SourceAttemptNotCompleted", "Smart Retake source attempts must be completed.");
        if (source.IsPassed)
            throw new BusinessRuleViolationException("SourceAttemptNotFailed", "Smart Retakes require a failed source attempt.");

        if (command.TopicId.HasValue &&
            !await subjectRepository.TopicBelongsToSubjectAsync(command.SubjectId, command.TopicId.Value, ct))
            throw new BusinessRuleViolationException("InvalidSmartRetakeScope", "Topic does not belong to the selected subject.");

        var activeMistakes = await mistakeBankRepository.GetActiveForUserAsync(command.UserId, ct);
        var sourceMistakes = activeMistakes
            .Where(m => m.TopicId == command.TopicId || (!command.TopicId.HasValue && m.TopicId > 0))
            .OrderByDescending(m => m.TimesMissed)
            .ThenByDescending(m => m.LastMissedAt)
            .ToList();

        var result = new List<SmartRetakeItemDto>();
        var selectedIds = new HashSet<int>();

        foreach (var mistake in sourceMistakes)
        {
            if (result.Count >= command.QuestionCount)
                break;

            if (selectedIds.Add(mistake.QuestionId))
                result.Add(new SmartRetakeItemDto(mistake.QuestionId, "missed", mistake.Id, null));

            var original = await questionRepository.GetByIdAsync(mistake.QuestionId, ct);
            if (original is null)
                continue;

            var siblingIds = original.ModelInstances
                .Select(mi => mi.QuestionModelId)
                .Distinct()
                .ToList();

            if (siblingIds.Count == 0)
                continue;

            var siblingPool = await questionRepository.GetBySubjectIdAsync(command.SubjectId, ct);
            var siblings = siblingPool
                .Where(q => q.Id != mistake.QuestionId)
                .Where(q => !command.TopicId.HasValue || q.TopicId == command.TopicId.Value)
                .Where(q => q.ModelInstances.Any(mi => siblingIds.Contains(mi.QuestionModelId)))
                .OrderBy(q => q.ModelInstances
                    .Where(mi => siblingIds.Contains(mi.QuestionModelId))
                    .Select(mi => mi.VariationType)
                    .Select(v => v switch
                    {
                        "numbers" => 0,
                        "diagram" => 1,
                        "reworded" => 2,
                        "exact" => 3,
                        _ => 4
                    })
                    .DefaultIfEmpty(4)
                    .Min())
                .ThenBy(q => q.Id)
                .ToList();

            foreach (var sibling in siblings)
            {
                if (result.Count >= command.QuestionCount)
                    break;

                if (selectedIds.Add(sibling.Id))
                {
                    var variation = sibling.ModelInstances
                        .FirstOrDefault(mi => siblingIds.Contains(mi.QuestionModelId))?.VariationType;
                    result.Add(new SmartRetakeItemDto(sibling.Id, "sibling", mistake.Id, variation));
                }
            }
        }

        if (result.Count < command.QuestionCount)
        {
            var topicIds = sourceMistakes.Select(m => m.TopicId).Distinct().ToList();
            if (command.TopicId.HasValue)
                topicIds = [command.TopicId.Value];

            foreach (var topicId in topicIds)
            {
                var topicQuestions = await questionRepository.GetByTopicIdAsync(topicId, ct);
                foreach (var fallback in topicQuestions.OrderBy(q => q.Id))
                {
                    if (result.Count >= command.QuestionCount)
                        break;

                    if (selectedIds.Add(fallback.Id))
                        result.Add(new SmartRetakeItemDto(fallback.Id, "fallback", null, null));
                }
            }
        }

        if (result.Count == 0)
            throw new BusinessRuleViolationException("NoSmartRetakeQuestions", "No missed, sibling, or topic-fallback questions are available.");

        var selectedCount = result.Count;
        var attempt = new Attempt(command.UserId, command.SubjectId, command.TopicId, selectedCount, command.TimeLimitMinutes);
        attempt.MarkAsSmartRetake(command.SourceAttemptId);
        await attemptRepository.AddAsync(attempt, ct);
        await unitOfWork.SaveChangesAsync(ct);

        attempt.AddSelectedQuestions(result.Select(i => i.QuestionId));
        foreach (var selected in attempt.SelectedQuestions)
        {
            var item = result.Single(i => i.QuestionId == selected.QuestionId);
            selected.SetSmartRetakeMetadata(item.Role, item.SourceMistakeEntryId);
        }

        await unitOfWork.CommitAsync(ct);

        return new SmartRetakeResponse(attempt.Id, selectedCount, command.TimeLimitMinutes, result);
    }
}
