namespace JamQuest.Application.Interfaces;

/// <summary>
/// Persistence for per-student personal study notes. Reads return no-tracking
/// entities except <see cref="GetTrackedByIdAsync"/>, which loads the entity for
/// mutation by the generation pipeline (commits belong to <see cref="IUnitOfWork"/>).
/// </summary>
public interface IStudentStudyNoteRepository
{
    Task AddAsync(StudentStudyNote note, CancellationToken ct = default);

    /// <summary>Tracked load for mutation (pipeline completion/failure).</summary>
    Task<StudentStudyNote?> GetTrackedByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Owner-scoped read: only the owning student's note is returned.</summary>
    Task<StudentStudyNote?> GetByIdAsync(int id, int userId, CancellationToken ct = default);

    /// <summary>The student's notes, newest first, paged.</summary>
    Task<PagedResult<StudentStudyNote>> GetMineAsync(int userId, int page, int pageSize, CancellationToken ct = default);

    /// <summary>The student's most recently created note for a topic, in any status.</summary>
    Task<StudentStudyNote?> GetLatestForTopicAsync(int userId, int topicId, CancellationToken ct = default);

    /// <summary>How many personal notes the student created at or after <paramref name="fromUtc"/>.</summary>
    Task<int> CountCreatedSinceAsync(int userId, DateTime fromUtc, CancellationToken ct = default);
}
