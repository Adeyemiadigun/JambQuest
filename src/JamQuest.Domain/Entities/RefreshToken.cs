namespace JamQuest.Domain.Entities;

public class RefreshToken
{
    private RefreshToken() { } // EF Core

    public RefreshToken(int userId, string tokenHash, DateTime expiresAt)
    {
        if (userId <= 0) throw new ArgumentException("User ID is required.", nameof(userId));
        if (string.IsNullOrWhiteSpace(tokenHash)) throw new ArgumentException("Token hash is required.", nameof(tokenHash));

        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt.Kind == DateTimeKind.Utc ? expiresAt : DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc);
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public User User { get; private set; } = null!;

    public bool IsRevoked => RevokedAt is not null;
    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;

    public void Revoke(string? replacementTokenHash = null)
    {
        if (RevokedAt is not null) return;

        RevokedAt = DateTime.UtcNow;
        ReplacedByTokenHash = string.IsNullOrWhiteSpace(replacementTokenHash) ? null : replacementTokenHash;
    }
}
