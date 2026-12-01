using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(AppDbContext db) : base(db) { }

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        Db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public Task RevokeAllActiveForUserAsync(int userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        // Atomic set-based SQL update avoids xmin contention if multiple sessions refresh concurrently.
        return Db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now), ct);
    }

    public Task<int> DeleteExpiredAndRevokedOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default) =>
        Db.RefreshTokens
            .Where(t => t.ExpiresAt < cutoffUtc || (t.RevokedAt != null && t.RevokedAt < cutoffUtc))
            .ExecuteDeleteAsync(ct);
}
