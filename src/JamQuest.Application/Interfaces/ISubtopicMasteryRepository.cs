namespace JamQuest.Application.Interfaces;

public interface ISubtopicMasteryRepository
{
    Task<SubtopicMastery?> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default);
    Task<List<SubtopicMastery>> GetByUserAndSubtopicsAsync(int userId, IReadOnlyCollection<int> subtopicIds, CancellationToken ct = default);
    Task<List<SubtopicMastery>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task AddAsync(SubtopicMastery mastery, CancellationToken ct = default);
}
