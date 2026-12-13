using JamQuest.Application.Options;

namespace JamQuest.Application.Features.StudyNotes.Commands;

public record GenerateStudyNoteCommand(int TopicId, int RequestedByUserId) : IRequest<StudyNoteGenerationJobStatus>;

public class GenerateStudyNoteCommandValidator : AbstractValidator<GenerateStudyNoteCommand>
{
    public GenerateStudyNoteCommandValidator()
    {
        RuleFor(x => x.TopicId).GreaterThan(0).WithMessage("Valid topic is required.");
        RuleFor(x => x.RequestedByUserId).GreaterThan(0).WithMessage("Valid user is required.");
    }
}

/// <summary>
/// Admin request to (re)generate the shared note for a topic. Fails fast when the
/// AI feature is not configured, when the topic does not exist (404, before the
/// cap check so a bad id never burns a daily-cap slot), or today's global
/// generation cap is reached; otherwise enqueues a shared job (the queue
/// dedupes against an active job).
/// </summary>
public class GenerateStudyNoteCommandHandler(
    IStudyNoteGenerationJobQueue jobQueue,
    IStudyNoteGenerationJobRepository generationJobRepository,
    ITopicPrerequisiteRepository topicPrerequisiteRepository,
    AiStudyNotesOptions options) : IRequestHandler<GenerateStudyNoteCommand, StudyNoteGenerationJobStatus>
{
    public async Task<StudyNoteGenerationJobStatus> Handle(GenerateStudyNoteCommand command, CancellationToken ct)
    {
        if (!options.IsConfigured)
        {
            throw new BusinessRuleViolationException(
                "AiNotConfigured",
                "AI study-note generation is not configured. Enable AiStudyNotes and configure the Gemini API key and generator/verifier models.");
        }

        if (!await topicPrerequisiteRepository.TopicExistsAsync(command.TopicId, ct))
            throw new EntityNotFoundException("Topic", command.TopicId);

        var todayUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        var createdToday = await generationJobRepository.CountCreatedSinceAsync(todayUtc, ct);
        if (createdToday >= options.MaxGenerationsPerDay)
        {
            throw new BusinessRuleViolationException(
                "GenerationDailyCapReached",
                "The daily AI study-note generation limit has been reached. Try again tomorrow.");
        }

        return await jobQueue.EnqueueAsync(
            GenerationKind.Shared,
            command.TopicId,
            command.RequestedByUserId,
            studentStudyNoteId: null,
            ct);
    }
}
