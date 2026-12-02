namespace JamQuest.Application.Interfaces;

public record QuestionModelJobStatus(
    Guid JobId,
    int SubjectId,
    double SimilarityThreshold,
    string Status,
    int? ComputedModels,
    string? Error,
    DateTime EnqueuedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc);

public interface IQuestionModelJobQueue
{
    Task<QuestionModelJobStatus> EnqueueAsync(int subjectId, double similarityThreshold, CancellationToken ct = default);
    Task<QuestionModelJobStatus?> GetStatusAsync(Guid jobId, CancellationToken ct = default);
}
