namespace JamQuest.Application.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default);
    Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default);
    Task RevokeAllActiveForUserAsync(int userId, CancellationToken ct = default);
    Task<int> DeleteExpiredAndRevokedOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default);
}
