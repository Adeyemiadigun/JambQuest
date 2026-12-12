namespace JamQuest.Domain.Entities;

/// <summary>
/// "Save this shared topic note for later" bookmark owned by one student. Unique per
/// (UserId, TopicId) so re-saving is idempotent at the database level.
/// </summary>
public class StudentSavedStudyNote
{
    private StudentSavedStudyNote() { } // EF Core

    public StudentSavedStudyNote(int userId, int topicId, DateTime utcNow)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId), "User ID must be positive.");
        if (topicId <= 0) throw new ArgumentOutOfRangeException(nameof(topicId), "Topic ID must be positive.");
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));

        UserId = userId;
        TopicId = topicId;
        CreatedAtUtc = utcNow;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int TopicId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public User User { get; private set; } = null!;
    public Topic Topic { get; private set; } = null!;
}
