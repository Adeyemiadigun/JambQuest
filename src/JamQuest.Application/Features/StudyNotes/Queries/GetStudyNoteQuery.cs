namespace JamQuest.Application.Features.StudyNotes.Queries;

public record GetStudyNoteQuery(int SubtopicId) : IRequest<StudyNoteDto?>;

public class GetStudyNoteQueryHandler : IRequestHandler<GetStudyNoteQuery, StudyNoteDto?>
{
    private readonly IStudyNoteRepository _studyNoteRepository;

    public GetStudyNoteQueryHandler(IStudyNoteRepository studyNoteRepository)
    {
        _studyNoteRepository = studyNoteRepository;
    }

    public async Task<StudyNoteDto?> Handle(GetStudyNoteQuery query, CancellationToken ct)
    {
        var note = await _studyNoteRepository.GetBySubtopicIdAsync(query.SubtopicId, ct);
        if (note is null) return null;

        return new StudyNoteDto(
            note.SubtopicId,
            note.Title,
            note.Content,
            note.KeyConcepts,
            note.KeyFormulas,
            note.WorkedExample,
            note.VideoUrl
        );
    }
}
