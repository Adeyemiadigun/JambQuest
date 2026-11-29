namespace JamQuest.Domain.Entities;

public class User
{
    private User() { } // EF Core

    public User(string email, string passwordHash, string role = "Student")
    {
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        if (string.IsNullOrWhiteSpace(role)) throw new ArgumentException("Role is required.", nameof(role));

        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Role = role.Trim();
        CreatedAt = DateTime.UtcNow;
        IsActive = true;
    }

    public int Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public bool IsActive { get; private set; }
    public string Role { get; private set; } = "Student";

    public UserStreak? Streak { get; private set; }
    public ICollection<Attempt> Attempts { get; private set; } = new List<Attempt>();
    public ICollection<SubtopicMastery> Masteries { get; private set; } = new List<SubtopicMastery>();
    public ICollection<QuestionReport> Reports { get; private set; } = new List<QuestionReport>();
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    public void UpdatePassword(string newPasswordHash)
    {
        PasswordHash = string.IsNullOrWhiteSpace(newPasswordHash) ? throw new ArgumentException("Password hash is required.", nameof(newPasswordHash)) : newPasswordHash;
    }

    public void SetRole(string role)
    {
        if (string.IsNullOrWhiteSpace(role)) throw new ArgumentException("Role is required.", nameof(role));
        Role = role.Trim();
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
