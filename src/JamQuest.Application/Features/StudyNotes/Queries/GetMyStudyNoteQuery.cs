namespace JamQuest.Application.Features.StudyNotes.Queries;

/// <summary>One of the caller's personal notes (owner-scoped; the polling target).</summary>
public record GetMyStudyNoteQuery(int UserId, int NoteId) : IRequest<StudentStudyNoteDto?>;

public class GetMyStudyNoteQueryValidator : AbstractValidator<GetMyStudyNoteQuery>
{
    public GetMyStudyNoteQueryValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Valid user is required.");
        RuleFor(x => x.NoteId).GreaterThan(0).WithMessage("Valid note is required.");
    }
}

/// <summary>
/// Owner-scoped personal-note read: another student's note returns null (the
/// controller maps that to 404, never leaking existence). A processing note
/// is reconciled against its generation job first (Task 6 I1), so a note
/// orphaned by a worker-terminal path surfaces as failed instead of
/// processing forever.
/// </summary>
public class GetMyStudyNoteQueryHandler(
    IStudentStudyNoteRepository studentStudyNoteRepository,
    IStudyNoteGenerationJobRepository generationJobRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<GetMyStudyNoteQuery, StudentStudyNoteDto?>
{
    public async Task<StudentStudyNoteDto?> Handle(GetMyStudyNoteQuery query, CancellationToken ct)
    {
        var note = await studentStudyNoteRepository.GetByIdAsync(query.NoteId, query.UserId, ct);
        if (note is null) return null;

        var reconciled = await PersonalStudyNoteReconciliation.ReconcileIfOrphanedAsync(
            note, studentStudyNoteRepository, generationJobRepository, unitOfWork, DateTime.UtcNow, ct);

        return StudentStudyNoteDtoMapper.ToDto(reconciled ?? note);
    }
}
