namespace JamQuest.Domain.Entities;

public class StudyNote
{
    private StudyNote() { } // EF Core

    public StudyNote(int subtopicId, string title, string content, string? keyConcepts, string? keyFormulas, string? workedExample, string? videoUrl)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title is required.", nameof(title));
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Content is required.", nameof(content));

        SubtopicId = subtopicId;
        Title = title.Trim();
        Content = content.Trim();
        KeyConcepts = keyConcepts?.Trim();
        KeyFormulas = keyFormulas?.Trim();
        WorkedExample = workedExample?.Trim();
        VideoUrl = videoUrl?.Trim();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        IsAiGenerated = false;
    }

    public int Id { get; private set; }
    public int SubtopicId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? KeyConcepts { get; private set; } // JSON array string
    public string? KeyFormulas { get; private set; }
    public string? WorkedExample { get; private set; }
    public string? VideoUrl { get; private set; }
    public bool IsAiGenerated { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public Subtopic Subtopic { get; private set; } = null!;

    public void UpdateContent(string title, string content, string? keyConcepts, string? keyFormulas, string? workedExample, string? videoUrl, bool isAiGenerated)
    {
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("Title is required.", nameof(title)) : title.Trim();
        Content = string.IsNullOrWhiteSpace(content) ? throw new ArgumentException("Content is required.", nameof(content)) : content.Trim();
        KeyConcepts = keyConcepts?.Trim();
        KeyFormulas = keyFormulas?.Trim();
        WorkedExample = workedExample?.Trim();
        VideoUrl = videoUrl?.Trim();
        IsAiGenerated = isAiGenerated;
        UpdatedAt = DateTime.UtcNow;
    }
}
