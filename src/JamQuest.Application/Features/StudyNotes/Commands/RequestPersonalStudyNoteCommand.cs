using JamQuest.Application.Options;

namespace JamQuest.Application.Features.StudyNotes.Commands;

/// <summary>Optional JSON body for <c>POST topic/{topicId}/request-personal</c>.</summary>
public record RequestPersonalStudyNoteRequest(string? FocusText);

public record RequestPersonalStudyNoteCommand(int UserId, int TopicId, string? FocusText = null) : IRequest<StudentStudyNoteDto>;

public class RequestPersonalStudyNoteCommandValidator : AbstractValidator<RequestPersonalStudyNoteCommand>
{
    public RequestPersonalStudyNoteCommandValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Valid user is required.");
        RuleFor(x => x.TopicId).GreaterThan(0).WithMessage("Valid topic is required.");
        RuleFor(x => x.FocusText).MaximumLength(500);
    }
}

/// <summary>
/// Student request for a personal version of a topic note. Rule order:
/// not configured fails fast; a nonexistent topic is a 404
/// (<c>EntityNotFoundException</c>) before any insert; a still-processing latest note is returned
/// idempotently; a ready latest note inside the cooldown is returned; the
/// per-student and global daily caps fail next; otherwise a new processing
/// note is created, committed, and its personal generation job enqueued
/// (the queue creates the job row in its own scope, so the commit must land
/// first for the note id the job links to). Before the processing/cooldown
/// return logic, an orphaned processing note is reconciled to failed
/// (Task 6 I1) so a stuck note never cements the request path.
/// </summary>
public class RequestPersonalStudyNoteCommandHandler(
    IStudentStudyNoteRepository studentStudyNoteRepository,
    IStudyNoteGenerationJobRepository generationJobRepository,
    IStudyNoteGenerationJobQueue jobQueue,
    ITopicPrerequisiteRepository topicPrerequisiteRepository,
    IUnitOfWork unitOfWork,
    AiStudyNotesOptions options) : IRequestHandler<RequestPersonalStudyNoteCommand, StudentStudyNoteDto>
{
    public async Task<StudentStudyNoteDto> Handle(RequestPersonalStudyNoteCommand command, CancellationToken ct)
    {
        if (!options.IsConfigured)
        {
            throw new BusinessRuleViolationException(
                "AiNotConfigured",
                "AI study-note generation is not configured. Enable AiStudyNotes and configure the Gemini API key and generator/verifier models.");
        }

        if (!await topicPrerequisiteRepository.TopicExistsAsync(command.TopicId, ct))
            throw new EntityNotFoundException("Topic", command.TopicId);

        var utcNow = DateTime.UtcNow;
        var latest = await studentStudyNoteRepository.GetLatestForTopicAsync(command.UserId, command.TopicId, ct);

        var current = latest;
        if (latest is not null
            && string.Equals(latest.Status, StudentStudyNoteStatus.Processing, StringComparison.OrdinalIgnoreCase))
        {
            var reconciled = await PersonalStudyNoteReconciliation.ReconcileIfOrphanedAsync(
                latest, studentStudyNoteRepository, generationJobRepository, unitOfWork, utcNow, ct);
            if (reconciled is null)
                return StudentStudyNoteDtoMapper.ToDto(latest);

            // Orphan marked failed above; fall through to caps/creation so
            // this request starts a fresh generation instead of returning
            // the stuck note.
            current = reconciled;
        }

        if (current is not null
            && string.Equals(current.Status, StudentStudyNoteStatus.Ready, StringComparison.OrdinalIgnoreCase))
        {
            // Cooldown counts from when the note became ready (its completion),
            // falling back to creation for a ready note without the stamp.
            var readyAtUtc = current.CompletedAtUtc ?? current.CreatedAtUtc;
            if (utcNow - readyAtUtc < TimeSpan.FromHours(options.PersonalCooldownHours))
                return StudentStudyNoteDtoMapper.ToDto(current);
        }

        var todayUtc = DateTime.SpecifyKind(utcNow.Date, DateTimeKind.Utc);

        var createdByStudentToday = await studentStudyNoteRepository.CountCreatedSinceAsync(command.UserId, todayUtc, ct);
        if (createdByStudentToday >= options.MaxPersonalGenerationsPerDayPerStudent)
        {
            throw new BusinessRuleViolationException(
                "PersonalNoteCooldown",
                "You have reached today's limit for personal study-note generation. Try again tomorrow.");
        }

        var createdToday = await generationJobRepository.CountCreatedSinceAsync(todayUtc, ct);
        if (createdToday >= options.MaxGenerationsPerDay)
        {
            throw new BusinessRuleViolationException(
                "GenerationDailyCapReached",
                "The daily AI study-note generation limit has been reached. Try again tomorrow.");
        }

        var focusText = string.IsNullOrWhiteSpace(command.FocusText) ? null : command.FocusText.Trim();
        var note = new StudentStudyNote(command.UserId, command.TopicId, utcNow, focusText);
        await studentStudyNoteRepository.AddAsync(note, ct);
        await unitOfWork.CommitAsync(ct);

        var enqueued = await jobQueue.EnqueueAsync(
            GenerationKind.Personal,
            command.TopicId,
            command.UserId,
            note.Id,
            ct);

        // I-3: under true concurrency the queue dedupes onto an existing active
        // job linked to a different (earlier) note. This request's note would be
        // orphaned in processing, so fail it immediately (committed) and return
        // the job's existing note instead.
        if (enqueued.StudentStudyNoteId != note.Id)
        {
            note.Fail(PersonalStudyNoteReconciliation.UserSafeError, DateTime.UtcNow);
            await unitOfWork.CommitAsync(ct);

            if (enqueued.StudentStudyNoteId is int existingNoteId)
            {
                var existing = await studentStudyNoteRepository.GetByIdAsync(existingNoteId, command.UserId, ct);
                if (existing is not null)
                    return StudentStudyNoteDtoMapper.ToDto(existing);
            }
        }

        return StudentStudyNoteDtoMapper.ToDto(note);
    }
}
