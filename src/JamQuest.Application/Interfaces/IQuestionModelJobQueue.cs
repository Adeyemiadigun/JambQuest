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
    QuestionModelJobStatus Enqueue(int subjectId, double similarityThreshold);
    QuestionModelJobStatus? GetStatus(Guid jobId);
}
