namespace JamQuest.Application.Features.StudyNotes.Commands;

public record ReviewStudyNoteRequest(string Action);

public record ReviewStudyNoteCommand(int TopicId, string Action) : IRequest;

public class ReviewStudyNoteCommandValidator : AbstractValidator<ReviewStudyNoteCommand>
{
    public ReviewStudyNoteCommandValidator()
    {
        RuleFor(x => x.TopicId).GreaterThan(0).WithMessage("Valid topic is required.");
        RuleFor(x => x.Action)
            .Must(action => string.Equals(action?.Trim(), "approve", StringComparison.OrdinalIgnoreCase)
                || string.Equals(action?.Trim(), "reject", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Action must be 'approve' or 'reject'.");
    }
}

/// <summary>
/// Admin review decision for a shared note: approve publishes it (stamping
/// PublishedAtUtc), reject moves it to draft. Editing content stays on the
/// upsert endpoint, which also publishes.
/// </summary>
public class ReviewStudyNoteCommandHandler(
    IStudyNoteRepository studyNoteRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<ReviewStudyNoteCommand>
{
    public async Task Handle(ReviewStudyNoteCommand command, CancellationToken ct)
    {
        var note = await studyNoteRepository.GetTrackedByTopicIdAsync(command.TopicId, ct)
            ?? throw new EntityNotFoundException("StudyNote", command.TopicId);

        switch ((command.Action ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "approve":
                note.Publish(DateTime.UtcNow);
                break;
            case "reject":
                note.MarkDraft();
                break;
            default:
                throw new BusinessRuleViolationException(
                    "InvalidReviewAction",
                    "Action must be 'approve' or 'reject'.");
        }

        await unitOfWork.CommitAsync(ct);
    }
}
