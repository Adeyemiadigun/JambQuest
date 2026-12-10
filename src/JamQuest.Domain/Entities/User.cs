namespace JamQuest.Domain.Entities;

public static class UserRoles
{
    public const string Student = "Student";
    public const string Admin = "Admin";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Student, Admin };

    public static string Normalize(string role)
    {
        if (string.IsNullOrWhiteSpace(role))
            throw new ArgumentException("Role is required.", nameof(role));

        var trimmed = role.Trim();
        if (trimmed.Equals(Student, StringComparison.OrdinalIgnoreCase)) return Student;
        if (trimmed.Equals(Admin, StringComparison.OrdinalIgnoreCase)) return Admin;

        throw new ArgumentException($"Unsupported role '{role}'. Allowed roles: {Student}, {Admin}.", nameof(role));
    }
}

public class User
{
    private User() { } // EF Core

    public User(string email, string passwordHash, string role = UserRoles.Student)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));

        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Role = UserRoles.Normalize(role);
        CreatedAt = DateTime.UtcNow;
        IsActive = true;
    }

    public int Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastActiveAt { get; private set; }
    public bool IsActive { get; private set; }
    public string Role { get; private set; } = UserRoles.Student;

    public UserStreak? Streak { get; private set; }
    public ICollection<Attempt> Attempts { get; private set; } = new List<Attempt>();
    public ICollection<TopicMastery> Masteries { get; private set; } = new List<TopicMastery>();
    public ICollection<QuestionReport> Reports { get; private set; } = new List<QuestionReport>();
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    public void UpdatePassword(string newPasswordHash)
    {
        PasswordHash = string.IsNullOrWhiteSpace(newPasswordHash)
            ? throw new ArgumentException("Password hash is required.", nameof(newPasswordHash))
            : newPasswordHash;
    }

    public void SetRole(string role) => Role = UserRoles.Normalize(role);

    /// <summary>
    /// Records the most recent authenticated activity. The marker only moves forward, so a
    /// request that reaches the server late can never move last-seen backwards.
    /// </summary>
    public void RecordActivity(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("UTC timestamp required.", nameof(utcNow));

        if (LastActiveAt is null || utcNow > LastActiveAt.Value)
            LastActiveAt = utcNow;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
