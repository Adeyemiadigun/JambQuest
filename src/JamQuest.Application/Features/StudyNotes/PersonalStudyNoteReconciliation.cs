namespace JamQuest.Application.Features.StudyNotes;

/// <summary>
/// Maps a personal study-note entity onto its DTO. <c>SuggestedVideosJson</c>
/// passes through as-is: it is null when the pipeline found no video
/// candidates (Task 5 contract) and is never invented as <c>"[]"</c>.
/// </summary>
internal static class StudentStudyNoteDtoMapper
{
    public static StudentStudyNoteDto ToDto(StudentStudyNote note) => new(
        note.Id,
        note.UserId,
        note.TopicId,
        note.Title,
        note.Content,
        note.KeyConcepts,
        note.KeyFormulas,
        note.WorkedExample,
        note.VideoUrl,
        note.SuggestedVideosJson,
        note.SuggestedSearchQuery,
        note.Status,
        note.AiGrade,
        note.ErrorMessage,
        note.CreatedAtUtc,
        note.CompletedAtUtc,
        note.RequestFocus);
}

/// <summary>
/// Task 6 review item I1: a personal note can stay <c>processing</c> forever
/// when its generation job ends via a worker-terminal path that never touches
/// the note (generic worker failure, host-shutdown cancel, stale-job sweep).
/// Handlers that evaluate a personal note reconcile it first: the note's
/// generation job is looked up, and when the job is terminal
/// (failed/cancelled, or completed without the note becoming ready) — or the
/// note has been processing for over 30 minutes with no active (queued/
/// running) job — the note is marked failed with a generic user-safe message
/// on its tracked entity and committed, before any cooldown/return logic.
/// </summary>
internal static class PersonalStudyNoteReconciliation
{
    public const string UserSafeError = "AI generation failed. Please try again later.";

    private static readonly TimeSpan ProcessingStaleAfter = TimeSpan.FromMinutes(30);

    /// <summary>
    /// The tracked, reconciled note when it was orphaned and has now been
    /// marked failed; otherwise null (note untouched, still evaluated as-is).
    /// </summary>
    public static async Task<StudentStudyNote?> ReconcileIfOrphanedAsync(
        StudentStudyNote note,
        IStudentStudyNoteRepository studentStudyNoteRepository,
        IStudyNoteGenerationJobRepository generationJobRepository,
        IUnitOfWork unitOfWork,
        DateTime utcNow,
        CancellationToken ct)
    {
        if (!string.Equals(note.Status, StudentStudyNoteStatus.Processing, StringComparison.OrdinalIgnoreCase))
            return null;

        if (note.Id <= 0)
            return null;

        var job = await generationJobRepository.GetByStudentStudyNoteIdAsync(note.Id, ct);

        var isActive = job is not null
            && (string.Equals(job.Status, StudyNoteJobStatus.Queued, StringComparison.OrdinalIgnoreCase)
                || string.Equals(job.Status, StudyNoteJobStatus.Running, StringComparison.OrdinalIgnoreCase));

        // A completed job whose note is still processing never delivered a
        // ready note (a delivered note would be ready/failed, not processing),
        // so completed is terminal for reconciliation purposes too. An active
        // job protects the note regardless of age; the age rule applies only
        // when there is no active job (missing row, terminal row handled
        // above, or an unrecognised status).
        var isTerminal = job is not null
            && (string.Equals(job.Status, StudyNoteJobStatus.Failed, StringComparison.OrdinalIgnoreCase)
                || string.Equals(job.Status, StudyNoteJobStatus.Cancelled, StringComparison.OrdinalIgnoreCase)
                || string.Equals(job.Status, StudyNoteJobStatus.Completed, StringComparison.OrdinalIgnoreCase));

        var shouldFail = isTerminal
            || (!isActive && utcNow - note.CreatedAtUtc > ProcessingStaleAfter);

        if (!shouldFail)
            return null;

        // The reads handlers start from are no-tracking, so the failure must
        // land on the tracked entity for the unit-of-work commit to persist it.
        var tracked = await studentStudyNoteRepository.GetTrackedByIdAsync(note.Id, ct);
        if (tracked is null
            || !string.Equals(tracked.Status, StudentStudyNoteStatus.Processing, StringComparison.OrdinalIgnoreCase))
            return null;

        tracked.Fail(UserSafeError, utcNow);
        await unitOfWork.CommitAsync(ct);
        return tracked;
    }
}
