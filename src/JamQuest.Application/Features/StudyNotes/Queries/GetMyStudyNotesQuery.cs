namespace JamQuest.Application.Features.StudyNotes.Queries;

/// <summary>The caller's personal notes, newest first, paged.</summary>
public record GetMyStudyNotesQuery(int UserId, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<StudentStudyNoteDto>>;

public class GetMyStudyNotesQueryValidator : AbstractValidator<GetMyStudyNotesQuery>
{
    public GetMyStudyNotesQueryValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Valid user is required.");
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000).WithMessage("Page must be between 1 and 10000.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}

/// <summary>
/// The caller's personal notes, newest first. Processing items on the page
/// are reconciled against their generation jobs first (Task 6 I1) so an
/// orphaned note shows as failed instead of processing forever.
/// </summary>
public class GetMyStudyNotesQueryHandler(
    IStudentStudyNoteRepository studentStudyNoteRepository,
    IStudyNoteGenerationJobRepository generationJobRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<GetMyStudyNotesQuery, PagedResult<StudentStudyNoteDto>>
{
    public async Task<PagedResult<StudentStudyNoteDto>> Handle(GetMyStudyNotesQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var notes = await studentStudyNoteRepository.GetMineAsync(query.UserId, page, pageSize, ct);

        var utcNow = DateTime.UtcNow;
        var items = new List<StudentStudyNoteDto>(notes.Items.Count);
        foreach (var note in notes.Items)
        {
            var reconciled = await PersonalStudyNoteReconciliation.ReconcileIfOrphanedAsync(
                note, studentStudyNoteRepository, generationJobRepository, unitOfWork, utcNow, ct);
            items.Add(StudentStudyNoteDtoMapper.ToDto(reconciled ?? note));
        }

        return new PagedResult<StudentStudyNoteDto>(
            items, notes.Page, notes.PageSize, notes.TotalCount, notes.TotalPages);
    }
}
