using JamQuest.Domain.Services;

namespace JamQuest.Domain.Entities;

public class StudentStudyNote
{
    private StudentStudyNote() { } // EF Core

    public StudentStudyNote(int userId, int topicId, DateTime utcNow, string? requestFocus = null)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId), "User ID must be positive.");
        if (topicId <= 0) throw new ArgumentOutOfRangeException(nameof(topicId), "Topic ID must be positive.");
        EnsureUtc(utcNow);

        var normalizedFocus = string.IsNullOrWhiteSpace(requestFocus) ? null : requestFocus.Trim();
        if (normalizedFocus is not null && normalizedFocus.Length > 500)
            throw new ArgumentException("Request focus must be at most 500 characters.", nameof(requestFocus));

        UserId = userId;
        TopicId = topicId;
        RequestFocus = normalizedFocus;
        Status = StudentStudyNoteStatus.Processing;
        CreatedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int TopicId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? KeyConcepts { get; private set; }
    public string? KeyFormulas { get; private set; }
    public string? WorkedExample { get; private set; }
    public string? VideoUrl { get; private set; }
    public string? SuggestedVideosJson { get; private set; }
    public string? SuggestedSearchQuery { get; private set; }
    public string? RequestFocus { get; private set; }
    public string Status { get; private set; } = StudentStudyNoteStatus.Processing;
    public int? AiGrade { get; private set; }
    public string? AiGradeBreakdownJson { get; private set; }
    public string? PromptVersion { get; private set; }
    public string? GeneratorModel { get; private set; }
    public string? VerifierModel { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public User User { get; private set; } = null!;
    public Topic Topic { get; private set; } = null!;

    public void Complete(
        string title,
        string content,
        string? keyConcepts,
        string? keyFormulas,
        string? workedExample,
        string? videoUrl,
        string? suggestedVideosJson,
        string? suggestedSearchQuery,
        int grade,
        string? breakdownJson,
        string promptVersion,
        string generatorModel,
        string verifierModel,
        DateTime utcNow)
    {
        EnsureUtc(utcNow);
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title is required.", nameof(title));
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Content is required.", nameof(content));
        if (grade < 0 || grade > 100)
            throw new ArgumentOutOfRangeException(nameof(grade), "Grade must be between 0 and 100.");
        if (string.IsNullOrWhiteSpace(promptVersion)) throw new ArgumentException("Prompt version is required.", nameof(promptVersion));
        if (string.IsNullOrWhiteSpace(generatorModel)) throw new ArgumentException("Generator model is required.", nameof(generatorModel));
        if (string.IsNullOrWhiteSpace(verifierModel)) throw new ArgumentException("Verifier model is required.", nameof(verifierModel));

        Title = title.Trim();
        Content = content.Trim();
        KeyConcepts = keyConcepts?.Trim();
        KeyFormulas = keyFormulas?.Trim();
        WorkedExample = workedExample?.Trim();
        VideoUrl = videoUrl?.Trim();
        SuggestedVideosJson = suggestedVideosJson?.Trim();
        SuggestedSearchQuery = suggestedSearchQuery?.Trim();
        AiGrade = grade;
        AiGradeBreakdownJson = breakdownJson?.Trim();
        PromptVersion = promptVersion.Trim();
        GeneratorModel = generatorModel.Trim();
        VerifierModel = verifierModel.Trim();
        ErrorMessage = null;
        Status = StudentStudyNoteStatus.Ready;
        CompletedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void Fail(string error, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        if (string.IsNullOrWhiteSpace(error)) throw new ArgumentException("Error is required.", nameof(error));

        Status = StudentStudyNoteStatus.Failed;
        ErrorMessage = error.Length > 2000 ? error[..2000] : error;
        CompletedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    private static void EnsureUtc(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));
    }
}
