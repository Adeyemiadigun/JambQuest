namespace JamQuest.Domain.Entities;

public static class QuestionDifficulty
{
    public const string Easy = "easy";
    public const string Medium = "medium";
    public const string Hard = "hard";

    public static string Normalize(string difficulty)
    {
        if (string.IsNullOrWhiteSpace(difficulty))
            throw new ArgumentException("Difficulty is required.", nameof(difficulty));

        var normalized = difficulty.Trim().ToLowerInvariant();
        if (normalized is Easy or Medium or Hard) return normalized;

        throw new ArgumentException($"Unsupported difficulty '{difficulty}'. Allowed values: easy, medium, hard.", nameof(difficulty));
    }
}

public class Question
{
    private Question() { } // EF Core

    public Question(
        int topicId,
        string questionText,
        string? explanation,
        string? imageUrl,
        string difficulty,
        int? year,
        string? source,
        string examReference,
        bool hasDiagram,
        string? diagramDescription,
        ICollection<QuestionOption> options)
    {
        if (string.IsNullOrWhiteSpace(questionText)) throw new ArgumentException("Question text is required.", nameof(questionText));
        if (options is null || options.Count < 2) throw new ArgumentException("A question must have at least two options.", nameof(options));

        var distinctLetters = options.Select(o => o.OptionLetter).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        if (distinctLetters != options.Count)
            throw new InvalidOperationException("Question option letters must be unique.");

        var correctCount = options.Count(o => o.IsCorrect);
        if (correctCount != 1) throw new InvalidOperationException("A question must have exactly one correct option.");

        TopicId = topicId;
        QuestionText = questionText.Trim();
        Explanation = explanation?.Trim();
        ImageUrl = NormalizeImageUrl(imageUrl);
        Difficulty = QuestionDifficulty.Normalize(difficulty);
        Year = year;
        Source = source?.Trim();
        ExamReference = examReference?.Trim() ?? string.Empty;
        HasDiagram = hasDiagram;
        DiagramDescription = diagramDescription?.Trim();
        CreatedAt = DateTime.UtcNow;

        foreach (var option in options)
        {
            _options.Add(option);
        }
    }

    public int Id { get; private set; }
    public int TopicId { get; private set; }
    public string QuestionText { get; private set; } = string.Empty;
    public string? Explanation { get; private set; }
    public string? ImageUrl { get; private set; }
    public string Difficulty { get; private set; } = string.Empty;
    public int? Year { get; private set; }
    public string? Source { get; private set; }
    public string ExamReference { get; private set; } = string.Empty;
    public bool HasDiagram { get; private set; }
    public string? DiagramDescription { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Topic Topic { get; private set; } = null!;
    private readonly List<QuestionOption> _options = new();
    public IReadOnlyCollection<QuestionOption> Options => _options.AsReadOnly();
    public ICollection<AttemptAnswer> AttemptAnswers { get; private set; } = new List<AttemptAnswer>();
    public ICollection<QuestionReport> Reports { get; private set; } = new List<QuestionReport>();
    public ICollection<QuestionModelInstance> ModelInstances { get; private set; } = new List<QuestionModelInstance>();

    public void AttachImage(string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            throw new ArgumentException("Image URL is required.", nameof(imageUrl));

        ImageUrl = NormalizeImageUrl(imageUrl);
    }

    public void RemoveImage() => ImageUrl = null;

    public void UpdateContent(
        string questionText,
        string? explanation,
        string? imageUrl,
        string difficulty,
        int? year,
        string? source,
        string examReference,
        bool hasDiagram,
        string? diagramDescription)
    {
        QuestionText = string.IsNullOrWhiteSpace(questionText) ? throw new ArgumentException("Question text is required.", nameof(questionText)) : questionText.Trim();
        Explanation = explanation?.Trim();
        ImageUrl = NormalizeImageUrl(imageUrl);
        Difficulty = QuestionDifficulty.Normalize(difficulty);
        Year = year;
        Source = source?.Trim();
        ExamReference = examReference?.Trim() ?? string.Empty;
        HasDiagram = hasDiagram;
        DiagramDescription = diagramDescription?.Trim();
    }

    private static string? NormalizeImageUrl(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl)) return null;

        var trimmed = imageUrl.Trim();
        if (trimmed.Length > 500)
            throw new ArgumentException("Image URL must be 500 characters or fewer.", nameof(imageUrl));

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Image URL must be a valid HTTPS URL.", nameof(imageUrl));
        }

        return trimmed;
    }
}
