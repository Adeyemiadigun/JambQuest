namespace JamQuest.Application.Interfaces;

/// <summary>
/// Snapshot of one queued/running/finished AI study-note generation job,
/// returned by the queue so callers can poll progress. Named after the
/// <c>StudyNoteGenerationJob</c> entity (mirroring <c>QuestionModelJobStatus</c>);
/// the domain status-string constants stay in <c>StudyNoteJobStatus</c>.
/// </summary>
public record StudyNoteGenerationJobStatus(
    Guid JobId,
    string Kind,
    int TopicId,
    int? StudentStudyNoteId,
    int RequestedByUserId,
    string Status,
    int AttemptCount,
    int? FinalScore,
    string? Error,
    DateTime EnqueuedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc);

public interface IStudyNoteGenerationJobQueue
{
    /// <summary>
    /// Creates the generation job row (or returns the existing active job:
    /// at most one queued/running shared job per topic and one per
    /// student+topic for personal jobs) and signals the worker.
    /// </summary>
    Task<StudyNoteGenerationJobStatus> EnqueueAsync(string kind, int topicId, int requestedByUserId, int? studentStudyNoteId, CancellationToken ct = default);

    Task<StudyNoteGenerationJobStatus?> GetStatusAsync(Guid jobId, CancellationToken ct = default);
}
