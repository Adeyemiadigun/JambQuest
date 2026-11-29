namespace JamQuest.Application.Interfaces;

public interface IStudyNoteRepository
{
    Task<StudyNote?> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default);
    Task AddAsync(StudyNote note, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
