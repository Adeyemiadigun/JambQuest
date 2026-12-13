namespace JamQuest.Application.Features.StudyNotes.Commands;

public record UpsertStudyNoteRequest(
    string Title,
    string Content,
    string? KeyConcepts,
    string? KeyFormulas,
    string? WorkedExample,
    string? VideoUrl);

public record UpsertStudyNoteCommand(
    int TopicId,
    string Title,
    string Content,
    string? KeyConcepts,
    string? KeyFormulas,
    string? WorkedExample,
    string? VideoUrl) : IRequest<StudyNoteDto>;

public class UpsertStudyNoteCommandHandler(
    IStudyNoteRepository studyNoteRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpsertStudyNoteCommand, StudyNoteDto>
{
    public async Task<StudyNoteDto> Handle(UpsertStudyNoteCommand command, CancellationToken ct)
    {
        var existing = await studyNoteRepository.GetTrackedByTopicIdAsync(command.TopicId, ct);
        if (existing is null)
        {
            var note = new StudyNote(
                command.TopicId,
                command.Title,
                command.Content,
                command.KeyConcepts,
                command.KeyFormulas,
                command.WorkedExample,
                command.VideoUrl);

            await studyNoteRepository.AddAsync(note, ct);
            await unitOfWork.CommitAsync(ct);

            return ToDto(note);
        }

        // Preserve provenance: an admin editing an AI draft (approve-by-edit)
        // keeps IsAiGenerated; only purely manual notes stay false.
        existing.UpdateContent(
            command.Title,
            command.Content,
            command.KeyConcepts,
            command.KeyFormulas,
            command.WorkedExample,
            command.VideoUrl,
            isAiGenerated: existing.IsAiGenerated);
        existing.Publish(DateTime.UtcNow);

        await unitOfWork.CommitAsync(ct);
        return ToDto(existing);
    }

    private static StudyNoteDto ToDto(StudyNote note) => new(
        note.TopicId,
        note.Title,
        note.Content,
        note.KeyConcepts,
        note.KeyFormulas,
        note.WorkedExample,
        note.VideoUrl,
        note.Status,
        note.AiGrade,
        note.AiGradeBreakdownJson,
        note.SuggestedVideosJson,
        note.SuggestedSearchQuery,
        note.IsAiGenerated);
}

public class UpsertStudyNoteCommandValidator : AbstractValidator<UpsertStudyNoteCommand>
{
    public UpsertStudyNoteCommandValidator()
    {
        RuleFor(x => x.TopicId).GreaterThan(0).WithMessage("Valid topic is required.");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(10000);
        RuleFor(x => x.KeyConcepts).MaximumLength(4000);
        RuleFor(x => x.KeyFormulas).MaximumLength(2000);
        RuleFor(x => x.WorkedExample).MaximumLength(4000);
        RuleFor(x => x.VideoUrl)
            .MaximumLength(500)
            .Must(url => string.IsNullOrWhiteSpace(url) ||
                         (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
                          uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            .WithMessage("VideoUrl must be a valid HTTPS URL.");
    }
}