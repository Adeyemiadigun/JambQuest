namespace JamQuest.Domain.Entities;

public static class QuestionReportReasons
{
    public const string WrongAnswer = "wrong_answer";
    public const string WrongOption = "wrong_option";
    public const string Typo = "typo";
    public const string Other = "other";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { WrongAnswer, WrongOption, Typo, Other };

    public static string Normalize(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason is required.", nameof(reason));

        var normalized = reason.Trim().ToLowerInvariant();
        if (All.Contains(normalized)) return normalized;

        throw new ArgumentException(
            $"Unsupported report reason '{reason}'. Allowed values: {WrongAnswer}, {WrongOption}, {Typo}, {Other}.",
            nameof(reason));
    }
}

public class QuestionReport
{
    private QuestionReport() { } // EF Core

    public QuestionReport(int questionId, int? userId, string reason, string? description)
    {
        QuestionId = questionId;
        UserId = userId;
        Reason = QuestionReportReasons.Normalize(reason);
        Description = description?.Trim();
        Status = "open"; // open | reviewed | dismissed
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int QuestionId { get; private set; }
    public int? UserId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    public Question Question { get; private set; } = null!;
    public User? User { get; private set; }

    public void MarkReviewed() => Status = "reviewed";
    public void MarkDismissed() => Status = "dismissed";
    public void Reopen() => Status = "open";
}
