namespace JamQuest.Domain.Entities;

public class QuestionReport
{
    private QuestionReport() { } // EF Core

    public QuestionReport(int questionId, int? userId, string reason, string? description)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));

        QuestionId = questionId;
        UserId = userId;
        Reason = reason.Trim(); // wrong_answer | wrong_option | typo | other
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
