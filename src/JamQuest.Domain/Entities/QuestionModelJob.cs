namespace JamQuest.Domain.Entities;

public class QuestionModelJob
{
    private QuestionModelJob() { } // EF Core

    public QuestionModelJob(int subjectId, double similarityThreshold, DateTime enqueuedAtUtc)
    {
        if (subjectId <= 0)
            throw new ArgumentOutOfRangeException(nameof(subjectId), "Subject ID must be positive.");
        if (similarityThreshold <= 0 || similarityThreshold > 1)
            throw new ArgumentOutOfRangeException(nameof(similarityThreshold), "Similarity threshold must be in (0, 1].");
        if (enqueuedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(enqueuedAtUtc));

        Id = Guid.NewGuid();
        SubjectId = subjectId;
        SimilarityThreshold = similarityThreshold;
        Status = "queued";
        EnqueuedAtUtc = enqueuedAtUtc;
    }

    public Guid Id { get; private set; }
    public int SubjectId { get; private set; }
    public double SimilarityThreshold { get; private set; }
    public string Status { get; private set; } = "queued";
    public int? ComputedModels { get; private set; }
    public string? Error { get; private set; }
    public DateTime EnqueuedAtUtc { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public void MarkRunning(DateTime startedAtUtc)
    {
        if (startedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(startedAtUtc));

        Status = "running";
        StartedAtUtc = startedAtUtc;
    }

    public void MarkCompleted(int computedModels, DateTime completedAtUtc)
    {
        if (completedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(completedAtUtc));

        Status = "completed";
        ComputedModels = computedModels;
        Error = null;
        CompletedAtUtc = completedAtUtc;
    }

    public void MarkFailed(string error, DateTime completedAtUtc)
    {
        if (completedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(completedAtUtc));

        Status = "failed";
        Error = error.Length > 2000 ? error[..2000] : error;
        CompletedAtUtc = completedAtUtc;
    }

    public void MarkCancelled(string reason, DateTime completedAtUtc)
    {
        if (completedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(completedAtUtc));

        Status = "cancelled";
        Error = reason.Length > 2000 ? reason[..2000] : reason;
        CompletedAtUtc = completedAtUtc;
    }
}
