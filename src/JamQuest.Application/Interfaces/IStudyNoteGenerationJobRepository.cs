namespace JamQuest.Application.Interfaces;

/// <summary>
/// Persistence for AI study-note generation jobs. Reads return no-tracking
/// entities except <see cref="GetTrackedByIdAsync"/>, which loads the job for
/// mutation by the generation pipeline (commits belong to <see cref="IUnitOfWork"/>).
/// </summary>
public interface IStudyNoteGenerationJobRepository
{
    Task AddAsync(StudyNoteGenerationJob job, CancellationToken ct = default);

    /// <summary>Tracked load for mutation (pipeline status transitions).</summary>
    Task<StudyNoteGenerationJob?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// The active (queued or running) job for a kind/topic — filtered to the
    /// requesting student when <paramref name="userId"/> is given — or null.
    /// </summary>
    Task<StudyNoteGenerationJob?> GetActiveAsync(string kind, int topicId, int? userId, CancellationToken ct = default);

    /// <summary>How many jobs were enqueued at or after <paramref name="fromUtc"/>.</summary>
    Task<int> CountCreatedSinceAsync(DateTime fromUtc, CancellationToken ct = default);

    /// <summary>Recent jobs, newest first, optionally filtered by topic and/or status, paged.</summary>
    Task<PagedResult<StudyNoteGenerationJob>> GetRecentAsync(int? topicId, string? status, int page, int pageSize, CancellationToken ct = default);
}
