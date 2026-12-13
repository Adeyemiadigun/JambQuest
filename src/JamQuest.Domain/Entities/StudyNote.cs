using JamQuest.Domain.Services;

namespace JamQuest.Domain.Entities;

/// <summary>
/// Content fields of an AI-generated shared-note draft, before grade/status routing.
/// The Application layer maps its provider DTO onto this record; the Domain layer
/// owns the invariant checks applied when the draft is stored on a <see cref="StudyNote"/>.
/// </summary>
public sealed record SharedNoteDraft(
    string Title,
    string Content,
    string? KeyConcepts,
    string? KeyFormulas,
    string? WorkedExample,
    string? VideoUrl);

public class StudyNote
{
    private StudyNote() { } // EF Core

    public StudyNote(int topicId, string title, string content, string? keyConcepts, string? keyFormulas, string? workedExample, string? videoUrl)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title is required.", nameof(title));
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Content is required.", nameof(content));

        TopicId = topicId;
        Title = title.Trim();
        Content = content.Trim();
        KeyConcepts = keyConcepts?.Trim();
        KeyFormulas = keyFormulas?.Trim();
        WorkedExample = workedExample?.Trim();
        VideoUrl = videoUrl?.Trim();
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
        PublishedAtUtc = now;
        Status = StudyNoteStatus.Published;
        IsAiGenerated = false;
    }

    public int Id { get; private set; }
    public int TopicId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? KeyConcepts { get; private set; } // JSON array string
    public string? KeyFormulas { get; private set; }
    public string? WorkedExample { get; private set; }
    public string? VideoUrl { get; private set; }
    public bool IsAiGenerated { get; private set; }
    public string Status { get; private set; } = StudyNoteStatus.Published;
    public int? AiGrade { get; private set; }
    public string? AiGradeBreakdownJson { get; private set; }
    public string? PromptVersion { get; private set; }
    public string? GeneratorModel { get; private set; }
    public string? VerifierModel { get; private set; }
    public DateTime? GeneratedAtUtc { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public string? SuggestedSearchQuery { get; private set; }
    public string? SuggestedVideosJson { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public Topic Topic { get; private set; } = null!;

    public void UpdateContent(string title, string content, string? keyConcepts, string? keyFormulas, string? workedExample, string? videoUrl, bool isAiGenerated)
    {
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("Title is required.", nameof(title)) : title.Trim();
        Content = string.IsNullOrWhiteSpace(content) ? throw new ArgumentException("Content is required.", nameof(content)) : content.Trim();
        KeyConcepts = keyConcepts?.Trim();
        KeyFormulas = keyFormulas?.Trim();
        WorkedExample = workedExample?.Trim();
        VideoUrl = videoUrl?.Trim();
        IsAiGenerated = isAiGenerated;
        // Manual saves publish immediately (existing behaviour): editing through the
        // upsert endpoint is the admin approval path for AI drafts too.
        Status = StudyNoteStatus.Published;
        UpdatedAt = DateTime.UtcNow;
        PublishedAtUtc = UpdatedAt;
    }

    /// <summary>
    /// Stores a verifier-graded AI draft on this note. <paramref name="status"/> is the
    /// routing outcome (<see cref="StudyNoteStatus.Published"/>,
    /// <see cref="StudyNoteStatus.NeedsReview"/> or <see cref="StudyNoteStatus.Draft"/>)
    /// decided by the pipeline from the grade; publishing stamps
    /// <see cref="PublishedAtUtc"/>, any other status clears it.
    /// </summary>
    public void ApplyAiDraft(
        SharedNoteDraft draft,
        string status,
        int grade,
        string? breakdownJson,
        string promptVersion,
        string generatorModel,
        string verifierModel,
        string? searchQuery,
        string? videosJson,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(draft);
        EnsureUtc(utcNow);
        if (string.IsNullOrWhiteSpace(draft.Title)) throw new ArgumentException("Title is required.", nameof(draft));
        if (string.IsNullOrWhiteSpace(draft.Content)) throw new ArgumentException("Content is required.", nameof(draft));

        var normalizedStatus = status?.Trim();
        if (!StudyNoteStatus.IsValid(normalizedStatus))
            throw new ArgumentException($"Unsupported status '{status}'.", nameof(status));
        if (grade < 0 || grade > 100)
            throw new ArgumentOutOfRangeException(nameof(grade), "Grade must be between 0 and 100.");
        if (string.IsNullOrWhiteSpace(promptVersion)) throw new ArgumentException("Prompt version is required.", nameof(promptVersion));
        if (string.IsNullOrWhiteSpace(generatorModel)) throw new ArgumentException("Generator model is required.", nameof(generatorModel));
        if (string.IsNullOrWhiteSpace(verifierModel)) throw new ArgumentException("Verifier model is required.", nameof(verifierModel));

        Title = draft.Title.Trim();
        Content = draft.Content.Trim();
        KeyConcepts = draft.KeyConcepts?.Trim();
        KeyFormulas = draft.KeyFormulas?.Trim();
        WorkedExample = draft.WorkedExample?.Trim();
        VideoUrl = draft.VideoUrl?.Trim();
        IsAiGenerated = true;
        AiGrade = grade;
        AiGradeBreakdownJson = breakdownJson?.Trim();
        PromptVersion = promptVersion.Trim();
        GeneratorModel = generatorModel.Trim();
        VerifierModel = verifierModel.Trim();
        SuggestedSearchQuery = searchQuery?.Trim();
        SuggestedVideosJson = videosJson?.Trim();
        Status = normalizedStatus!;
        GeneratedAtUtc = utcNow;
        PublishedAtUtc = normalizedStatus == StudyNoteStatus.Published ? utcNow : null;
        UpdatedAt = utcNow;
    }

    public void Publish(DateTime utcNow)
    {
        EnsureUtc(utcNow);

        Status = StudyNoteStatus.Published;
        PublishedAtUtc = utcNow;
        UpdatedAt = utcNow;
    }

    public void MarkNeedsReview()
    {
        Status = StudyNoteStatus.NeedsReview;
        PublishedAtUtc = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkDraft()
    {
        Status = StudyNoteStatus.Draft;
        PublishedAtUtc = null;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void EnsureUtc(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));
    }
}
