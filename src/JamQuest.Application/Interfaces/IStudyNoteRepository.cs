namespace JamQuest.Application.Interfaces;

public interface IStudyNoteRepository
{
    Task<StudyNote?> GetByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task<StudyNote?> GetTrackedByTopicIdAsync(int topicId, CancellationToken ct = default);
    Task AddAsync(StudyNote note, CancellationToken ct = default);
}