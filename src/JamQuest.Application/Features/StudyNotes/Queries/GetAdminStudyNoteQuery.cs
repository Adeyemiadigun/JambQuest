namespace JamQuest.Application.Features.StudyNotes.Queries;

/// <summary>The shared note for a topic in any status (admin read, including drafts under review).</summary>
public record GetAdminStudyNoteQuery(int TopicId) : IRequest<StudyNoteDto?>;

public class GetAdminStudyNoteQueryValidator : AbstractValidator<GetAdminStudyNoteQuery>
{
    public GetAdminStudyNoteQueryValidator()
    {
        RuleFor(x => x.TopicId).GreaterThan(0).WithMessage("Valid topic is required.");
    }
}

public class GetAdminStudyNoteQueryHandler : IRequestHandler<GetAdminStudyNoteQuery, StudyNoteDto?>
{
    private readonly IStudyNoteRepository _studyNoteRepository;

    public GetAdminStudyNoteQueryHandler(IStudyNoteRepository studyNoteRepository)
    {
        _studyNoteRepository = studyNoteRepository;
    }

    public async Task<StudyNoteDto?> Handle(GetAdminStudyNoteQuery query, CancellationToken ct)
    {
        var note = await _studyNoteRepository.GetByTopicIdAsync(query.TopicId, ct);
        if (note is null) return null;

        return new StudyNoteDto(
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
            note.IsAiGenerated
        );
    }
}
