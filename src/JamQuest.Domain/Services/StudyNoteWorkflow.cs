namespace JamQuest.Domain.Services;

/// <summary>
/// Lifecycle status of a shared (per-topic) study note. Stored as a string so the
/// values stay readable in the database and agree with EF configuration defaults.
/// </summary>
public static class StudyNoteStatus
{
    public const string Draft = "draft";
    public const string Published = "published";
    public const string NeedsReview = "needs_review";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.Ordinal) { Draft, Published, NeedsReview };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && All.Contains(status);
}

/// <summary>Lifecycle status of a per-student personal study note.</summary>
public static class StudentStudyNoteStatus
{
    public const string Processing = "processing";
    public const string Ready = "ready";
    public const string Failed = "failed";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.Ordinal) { Processing, Ready, Failed };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && All.Contains(status);
}

/// <summary>Lifecycle status of a study-note generation job. Mirrors QuestionModelJob.</summary>
public static class StudyNoteJobStatus
{
    public const string Queued = "queued";
    public const string Running = "running";
    public const string Completed = "completed";
    public const string Failed = "failed";
    public const string Cancelled = "cancelled";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.Ordinal) { Queued, Running, Completed, Failed, Cancelled };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && All.Contains(status);
}

/// <summary>Who a generation job produces a note for: shared (per-topic) or personal (per-student).</summary>
public static class GenerationKind
{
    public const string Shared = "shared";
    public const string Personal = "personal";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.Ordinal) { Shared, Personal };

    public static bool IsValid(string? kind) =>
        !string.IsNullOrWhiteSpace(kind) && All.Contains(kind);

    public static string Normalize(string kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
            throw new ArgumentException("Kind is required.", nameof(kind));

        var trimmed = kind.Trim();
        if (trimmed.Equals(Shared, StringComparison.OrdinalIgnoreCase)) return Shared;
        if (trimmed.Equals(Personal, StringComparison.OrdinalIgnoreCase)) return Personal;

        throw new ArgumentException($"Unsupported kind '{kind}'. Allowed kinds: {Shared}, {Personal}.", nameof(kind));
    }
}
