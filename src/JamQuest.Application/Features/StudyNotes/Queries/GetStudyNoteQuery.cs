namespace JamQuest.Application.Features.StudyNotes.Queries;

public record GetStudyNoteQuery(int TopicId) : IRequest<StudyNoteDto?>;

public class GetStudyNoteQueryHandler : IRequestHandler<GetStudyNoteQuery, StudyNoteDto?>
{
    private readonly IStudyNoteRepository _studyNoteRepository;

    public GetStudyNoteQueryHandler(IStudyNoteRepository studyNoteRepository)
    {
        _studyNoteRepository = studyNoteRepository;
    }

    public async Task<StudyNoteDto?> Handle(GetStudyNoteQuery query, CancellationToken ct)
    {
        var note = await _studyNoteRepository.GetPublishedByTopicIdAsync(query.TopicId, ct);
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