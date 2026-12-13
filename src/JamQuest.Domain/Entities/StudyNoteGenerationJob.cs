using JamQuest.Domain.Services;

namespace JamQuest.Domain.Entities;

public class StudyNoteGenerationJob
{
    private StudyNoteGenerationJob() { } // EF Core

    public StudyNoteGenerationJob(string kind, int topicId, int requestedByUserId, int? studentStudyNoteId, DateTime enqueuedAtUtc)
    {
        Kind = GenerationKind.Normalize(kind);
        if (topicId <= 0)
            throw new ArgumentOutOfRangeException(nameof(topicId), "Topic ID must be positive.");
        if (requestedByUserId <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestedByUserId), "Requested-by user ID must be positive.");
        if (studentStudyNoteId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(studentStudyNoteId), "Student study note ID must be positive.");
        if (enqueuedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(enqueuedAtUtc));

        Id = Guid.NewGuid();
        TopicId = topicId;
        StudentStudyNoteId = studentStudyNoteId;
        RequestedByUserId = requestedByUserId;
        Status = StudyNoteJobStatus.Queued;
        EnqueuedAtUtc = enqueuedAtUtc;
    }

    public Guid Id { get; private set; }
    public string Kind { get; private set; } = GenerationKind.Shared;
    public int TopicId { get; private set; }
    public int? StudentStudyNoteId { get; private set; }
    public int RequestedByUserId { get; private set; }
    public string Status { get; private set; } = StudyNoteJobStatus.Queued;
    public int AttemptCount { get; private set; }
    public int? FinalScore { get; private set; }
    public string? Error { get; private set; }
    public DateTime EnqueuedAtUtc { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public void MarkRunning(DateTime startedAtUtc)
    {
        if (startedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(startedAtUtc));

        Status = StudyNoteJobStatus.Running;
        StartedAtUtc = startedAtUtc;
    }

    public void MarkCompleted(int? finalScore, int attemptCount, DateTime completedAtUtc, string? error = null)
    {
        if (completedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(completedAtUtc));
        if (attemptCount < 0)
            throw new ArgumentOutOfRangeException(nameof(attemptCount), "Attempt count cannot be negative.");
        if (finalScore is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(finalScore), "Final score must be between 0 and 100.");

        Status = StudyNoteJobStatus.Completed;
        FinalScore = finalScore;
        AttemptCount = attemptCount;
        // A completed job normally carries no error; the pipeline passes one only
        // when the graded draft was not applied (superseded by a manual edit).
        Error = string.IsNullOrWhiteSpace(error) ? null : error.Length > 2000 ? error[..2000] : error;
        CompletedAtUtc = completedAtUtc;
    }

    public void MarkFailed(string error, int attemptCount, DateTime completedAtUtc)
    {
        if (completedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(completedAtUtc));
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        if (attemptCount < 0)
            throw new ArgumentOutOfRangeException(nameof(attemptCount), "Attempt count cannot be negative.");

        Status = StudyNoteJobStatus.Failed;
        AttemptCount = attemptCount;
        Error = error.Length > 2000 ? error[..2000] : error;
        CompletedAtUtc = completedAtUtc;
    }

    public void MarkCancelled(string reason, DateTime completedAtUtc)
    {
        if (completedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(completedAtUtc));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        Status = StudyNoteJobStatus.Cancelled;
        Error = reason.Length > 2000 ? reason[..2000] : reason;
        CompletedAtUtc = completedAtUtc;
    }
}
