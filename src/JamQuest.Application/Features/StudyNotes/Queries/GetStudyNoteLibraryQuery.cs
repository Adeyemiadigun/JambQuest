namespace JamQuest.Application.Features.StudyNotes.Queries;

/// <summary>The caller's revision library: personal notes plus saved shared notes, newest first.</summary>
public record GetStudyNoteLibraryQuery(int UserId) : IRequest<IReadOnlyList<RevisionLibraryItemDto>>;

public class GetStudyNoteLibraryQueryValidator : AbstractValidator<GetStudyNoteLibraryQuery>
{
    public GetStudyNoteLibraryQueryValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Valid user is required.");
    }
}

/// <summary>
/// Revision-library composition, done in the handler from the existing
/// repositories: the student's personal notes (newest 100, the repository
/// page-size ceiling) plus saved topics whose shared note is currently
/// published. A saved topic surfaces only once its note is published — the
/// published lookup is repeated here so a topic saved before publication (or
/// unpublished since) stays out. Merged newest-first by each item's
/// <c>UpdatedAtUtc</c> (personal note update stamp, or the shared note's).
/// </summary>
public class GetStudyNoteLibraryQueryHandler(
    IStudentStudyNoteRepository studentStudyNoteRepository,
    IStudyNoteRepository studyNoteRepository) : IRequestHandler<GetStudyNoteLibraryQuery, IReadOnlyList<RevisionLibraryItemDto>>
{
    private const int PersonalPageSize = 100;

    public async Task<IReadOnlyList<RevisionLibraryItemDto>> Handle(GetStudyNoteLibraryQuery query, CancellationToken ct)
    {
        var personal = await studentStudyNoteRepository.GetMineAsync(query.UserId, page: 1, PersonalPageSize, ct);
        var savedTopics = await studyNoteRepository.GetSavedTopicsAsync(query.UserId, ct);

        var items = new List<RevisionLibraryItemDto>(personal.Items.Count + savedTopics.Count);

        foreach (var note in personal.Items)
        {
            items.Add(new RevisionLibraryItemDto(
                "personal",
                note.TopicId,
                note.Topic?.Name ?? string.Empty,
                note.Topic?.Subject?.Name ?? string.Empty,
                note.Id,
                note.Title,
                note.Status,
                note.UpdatedAtUtc));
        }

        foreach (var saved in savedTopics)
        {
            var published = await studyNoteRepository.GetPublishedByTopicIdAsync(saved.TopicId, ct);
            if (published is null)
                continue;

            items.Add(new RevisionLibraryItemDto(
                "saved",
                saved.TopicId,
                saved.TopicName,
                saved.SubjectName,
                null,
                published.Title,
                published.Status,
                published.UpdatedAt));
        }

        return items
            .OrderByDescending(item => item.UpdatedAtUtc)
            .ThenBy(item => item.Kind, StringComparer.Ordinal)
            .ThenBy(item => item.TopicId)
            .ToList();
    }
}
