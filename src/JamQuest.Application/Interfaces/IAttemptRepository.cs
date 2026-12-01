namespace JamQuest.Application.Interfaces;

public interface IAttemptRepository
{
    Task<Attempt?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Attempt?> GetByIdReadOnlyAsync(int id, CancellationToken ct = default);
    Task<List<Attempt>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<(int TotalAttempts, double AverageScore)> GetUserDashboardStatsAsync(int userId, CancellationToken ct = default);
    Task<List<Attempt>> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default);
    Task AddAsync(Attempt attempt, CancellationToken ct = default);
}
