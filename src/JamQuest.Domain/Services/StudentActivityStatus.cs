namespace JamQuest.Domain.Services;

/// <summary>
/// Classifies how recently a student was seen, so the admin roster can answer
/// "who is still here" without hard-coding day thresholds in query or UI code.
/// </summary>
public static class StudentActivityStatus
{
    public const string All = "all";
    public const string Active = "active";
    public const string Idle = "idle";
    public const string Dormant = "dormant";
    public const string NeverActive = "never_active";

    /// <summary>Seen within this many days counts as active.</summary>
    public const int ActiveWindowDays = 7;

    /// <summary>Beyond the active window and up to this many days counts as idle.</summary>
    public const int IdleWindowDays = 30;

    public static IReadOnlyList<string> Filters { get; } =
        [All, Active, Idle, Dormant, NeverActive];

    public static bool IsValidFilter(string? status) =>
        !string.IsNullOrWhiteSpace(status)
        && Filters.Contains(status, StringComparer.Ordinal);

    /// <summary>
    /// Buckets a student by last-seen. A student who has never been seen but who has
    /// attempted work is dormant rather than never-active, because the marker only
    /// exists from the release that introduced it.
    /// </summary>
    public static string Classify(DateTime? lastActiveAt, DateTime utcNow, bool hasActivity)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("UTC timestamp required.", nameof(utcNow));

        if (lastActiveAt is null)
            return hasActivity ? Dormant : NeverActive;

        var daysSinceSeen = (utcNow - lastActiveAt.Value).TotalDays;

        if (daysSinceSeen <= ActiveWindowDays) return Active;
        return daysSinceSeen <= IdleWindowDays ? Idle : Dormant;
    }
}
