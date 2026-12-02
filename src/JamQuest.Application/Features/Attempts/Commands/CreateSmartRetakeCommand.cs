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

        var sourceMistakes = (await mistakeBankRepository.GetActiveForUserByScopeAsync(
                command.UserId,
                command.SubjectId,
                command.TopicId,
                ct))
            .OrderByDescending(m => m.TimesMissed)
            .ThenByDescending(m => m.LastMissedAt)
            .ToList();

        var allModelIds = sourceMistakes
            .Where(m => m.Question is not null)
            .SelectMany(m => m.Question.ModelInstances)
            .Select(mi => mi.QuestionModelId)
            .Distinct()
            .ToList();

        var siblingCandidates = allModelIds.Count > 0
            ? await questionRepository.GetSiblingsByModelIdsAsync(command.SubjectId, command.TopicId, allModelIds, ct)
            : [];

        var siblingsByModelId = siblingCandidates
            .SelectMany(q => q.ModelInstances.Select(mi => (mi.QuestionModelId, Question: q)))
            .GroupBy(x => x.QuestionModelId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Question).DistinctBy(q => q.Id).ToList());

        var result = new List<SmartRetakeItemDto>();
        var selectedIds = new HashSet<int>();

        foreach (var mistake in sourceMistakes)
        {
            if (result.Count >= command.QuestionCount)
                break;

            if (selectedIds.Add(mistake.QuestionId))
                result.Add(new SmartRetakeItemDto(mistake.QuestionId, "missed", mistake.Id, null));

            var mistakeModelIds = mistake.Question?.ModelInstances
                .Select(mi => mi.QuestionModelId)
                .Distinct()
                .ToHashSet() ?? [];

            if (mistakeModelIds.Count == 0)
                continue;

            var siblings = mistakeModelIds
                .SelectMany(id => siblingsByModelId.TryGetValue(id, out var list) ? list : [])
                .DistinctBy(q => q.Id)
                .Where(q => q.Id != mistake.QuestionId)
                .Where(q => !command.TopicId.HasValue || q.TopicId == command.TopicId.Value)
                .OrderBy(q => q.ModelInstances
                    .Where(mi => mistakeModelIds.Contains(mi.QuestionModelId))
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
                        .FirstOrDefault(mi => mistakeModelIds.Contains(mi.QuestionModelId))?.VariationType;
                    result.Add(new SmartRetakeItemDto(sibling.Id, "sibling", mistake.Id, variation));
                }
            }
        }

        if (result.Count < command.QuestionCount)
        {
            var topicIds = command.TopicId.HasValue
                ? [command.TopicId.Value]
                : sourceMistakes.Select(m => m.TopicId).Distinct().ToList();

            var topicQuestionIds = await questionRepository.GetIdsByTopicIdsAsync(topicIds, ct);
            foreach (var topicId in topicIds)
            {
                if (!topicQuestionIds.TryGetValue(topicId, out var ids))
                    continue;

                foreach (var fallbackId in ids)
                {
                    if (result.Count >= command.QuestionCount)
                        break;

                    if (selectedIds.Add(fallbackId))
                        result.Add(new SmartRetakeItemDto(fallbackId, "fallback", null, null));
                }
            }
        }

        if (result.Count == 0)
            throw new BusinessRuleViolationException("NoSmartRetakeQuestions", "No missed, sibling, or topic-fallback questions are available.");

        var selectedCount = result.Count;
        var attempt = new Attempt(command.UserId, command.SubjectId, command.TopicId, selectedCount, command.TimeLimitMinutes);
        attempt.MarkAsSmartRetake(command.SourceAttemptId);

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await attemptRepository.AddAsync(attempt, token);
            await unitOfWork.SaveChangesAsync(token);

            attempt.AddSelectedQuestions(result.Select(i => i.QuestionId));
            foreach (var selected in attempt.SelectedQuestions)
            {
                var item = result.Single(i => i.QuestionId == selected.QuestionId);
                selected.SetSmartRetakeMetadata(item.Role, item.SourceMistakeEntryId);
            }

            await unitOfWork.CommitAsync(token);
        }, ct);

        return new SmartRetakeResponse(attempt.Id, selectedCount, command.TimeLimitMinutes, result);
    }
}
