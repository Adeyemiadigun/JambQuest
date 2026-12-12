namespace JamQuest.Application.Features.StudyNotes.Commands;

/// <summary>Save (<c>Saved = true</c>) or unsave a topic's shared note for the revision library.</summary>
public record SaveStudyNoteCommand(int UserId, int TopicId, bool Saved) : IRequest;

public class SaveStudyNoteCommandValidator : AbstractValidator<SaveStudyNoteCommand>
{
    public SaveStudyNoteCommandValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Valid user is required.");
        RuleFor(x => x.TopicId).GreaterThan(0).WithMessage("Valid topic is required.");
    }
}

/// <summary>
/// Bookmark/unbookmark the shared note for a topic. Saving is recorded even
/// when no published note exists for the topic yet — the library only surfaces
/// the save once the note is published. Both directions are idempotent:
/// saving an already-saved topic is a no-op (the (UserId, TopicId) unique
/// index is the backstop), and unsaving an unsaved topic still completes.
/// A nonexistent topic is a 404 (<c>EntityNotFoundException</c>) before any
/// insert, rather than a downstream FK failure.
/// </summary>
public class SaveStudyNoteCommandHandler(
    IStudyNoteRepository studyNoteRepository,
    ITopicPrerequisiteRepository topicPrerequisiteRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<SaveStudyNoteCommand>
{
    public async Task Handle(SaveStudyNoteCommand command, CancellationToken ct)
    {
        if (!await topicPrerequisiteRepository.TopicExistsAsync(command.TopicId, ct))
            throw new EntityNotFoundException("Topic", command.TopicId);

        if (command.Saved)
        {
            if (await studyNoteRepository.IsSavedAsync(command.UserId, command.TopicId, ct))
                return;

            await studyNoteRepository.SaveAsync(
                new StudentSavedStudyNote(command.UserId, command.TopicId, DateTime.UtcNow), ct);
        }
        else
        {
            await studyNoteRepository.RemoveSaveAsync(command.UserId, command.TopicId, ct);
        }

        await unitOfWork.CommitAsync(ct);
    }
}
