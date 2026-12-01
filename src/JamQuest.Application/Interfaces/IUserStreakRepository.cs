namespace JamQuest.Application.Interfaces;

public interface IUserStreakRepository
{
    Task<UserStreak?> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<UserStreak?> GetByUserIdReadOnlyAsync(int userId, CancellationToken ct = default);
    Task AddAsync(UserStreak streak, CancellationToken ct = default);
}
