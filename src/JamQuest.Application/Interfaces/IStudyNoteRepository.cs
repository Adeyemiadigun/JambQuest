namespace JamQuest.Application.Interfaces;

public interface IStudyNoteRepository
{
    Task<StudyNote?> GetByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task<StudyNote?> GetTrackedByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task AddAsync(StudyNote note, CancellationToken ct = default);

    /// <summary>The student-visible note for a topic, or null when no note is published for it.</summary>
    Task<StudyNote?> GetPublishedByTopicIdAsync(int topicId, CancellationToken ct = default);

    /// <summary>Topic ids that currently have a published shared study note.</summary>
    Task<IReadOnlyList<int>> GetPublishedTopicIdsAsync(CancellationToken ct = default);

    /// <summary>
    /// Admin review queue: <c>needs_review</c> notes and graded <c>draft</c> notes,
    /// most recently updated first, paged.
    /// </summary>
    Task<PagedResult<StudyNoteReviewItemDto>> GetReviewQueueAsync(int page, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// Everything generation needs for one topic: subject/topic names, prerequisite
    /// names, a grounding sample of bank questions and — when
    /// <paramref name="userId"/> is given — the student's mistake context in the
    /// topic (carrying <paramref name="focusText"/> through when supplied).
    /// Returns null when the topic does not exist.
    /// </summary>
    Task<StudyNoteGenerationContext?> BuildGenerationContextAsync(int topicId, int? userId, int sampleCount, string? focusText = null, CancellationToken ct = default);

    Task<bool> IsSavedAsync(int userId, int topicId, CancellationToken ct = default);
    Task SaveAsync(StudentSavedStudyNote save, CancellationToken ct = default);
    Task RemoveSaveAsync(int userId, int topicId, CancellationToken ct = default);

    /// <summary>
    /// Topics the student saved whose shared note is currently published,
    /// most recently saved first.
    /// </summary>
    Task<IReadOnlyList<(int TopicId, string TopicName, string SubjectName)>> GetSavedTopicsAsync(int userId, CancellationToken ct = default);
}
