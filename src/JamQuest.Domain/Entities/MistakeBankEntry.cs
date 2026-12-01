namespace JamQuest.Domain.Entities;

public enum MistakeStatus
{
    Active,
    Resolved
}

public class MistakeBankEntry
{
    private MistakeBankEntry() { }

    public MistakeBankEntry(int userId, int questionId, int topicId, DateTime utcNow)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        if (questionId <= 0) throw new ArgumentOutOfRangeException(nameof(questionId));
        if (topicId <= 0) throw new ArgumentOutOfRangeException(nameof(topicId));
        if (utcNow.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));

        UserId = userId;
        QuestionId = questionId;
        TopicId = topicId;
        Status = MistakeStatus.Active;
        ConsecutiveCorrect = 0;
        TimesMissed = 1;
        RelapseCount = 0;
        FirstMissedAt = utcNow;
        LastMissedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int QuestionId { get; private set; }
    public int TopicId { get; private set; }
    public MistakeStatus Status { get; private set; }
    public int ConsecutiveCorrect { get; private set; }
    public DateOnly? LastCorrectUtcDate { get; private set; }
    public int TimesMissed { get; private set; }
    public int RelapseCount { get; private set; }
    public DateTime FirstMissedAt { get; private set; }
    public DateTime LastMissedAt { get; private set; }
    public DateTime? LastCorrectAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public User User { get; private set; } = null!;
    public Question Question { get; private set; } = null!;
    public Topic Topic { get; private set; } = null!;

    public void RecordMiss(DateTime utcNow)
    {
        EnsureUtc(utcNow);

        if (Status == MistakeStatus.Resolved)
        {
            RelapseCount++;
            Status = MistakeStatus.Active;
            ResolvedAt = null;
        }

        TimesMissed++;
        ConsecutiveCorrect = 0;
        LastCorrectUtcDate = null;
        LastMissedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public bool RecordCorrect(DateOnly utcDate, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        if (LastCorrectUtcDate == utcDate)
        {
            UpdatedAt = utcNow;
            return false;
        }

        if (Status == MistakeStatus.Resolved)
            throw new InvalidOperationException("Resolved mistakes cannot receive progress credit.");

        if (LastCorrectUtcDate.HasValue && utcDate <= LastCorrectUtcDate.Value)
            throw new InvalidOperationException("Correct credit must use a later UTC date.");

        ConsecutiveCorrect++;
        LastCorrectUtcDate = utcDate;
        LastCorrectAt = utcNow;
        UpdatedAt = utcNow;

        if (ConsecutiveCorrect >= 2)
        {
            Status = MistakeStatus.Resolved;
            ResolvedAt = utcNow;
            ConsecutiveCorrect = 2;
            return true;
        }

        return false;
    }

    public void ReopenAsRelapse(DateTime utcNow)
    {
        EnsureUtc(utcNow);

        if (Status == MistakeStatus.Resolved)
        {
            Status = MistakeStatus.Active;
            ResolvedAt = null;
            RelapseCount++;
            ConsecutiveCorrect = 0;
            LastCorrectUtcDate = null;
            UpdatedAt = utcNow;
        }
    }

    private static void EnsureUtc(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));
    }
}
