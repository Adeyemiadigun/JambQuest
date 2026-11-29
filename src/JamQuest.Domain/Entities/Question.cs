namespace JamQuest.Domain.Entities;

public class Question
{
    private Question() { } // EF Core

    public Question(
        int subtopicId,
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
        if (options == null || !options.Any()) throw new ArgumentException("A question must have at least one option.", nameof(options));

        var correctCount = options.Count(o => o.IsCorrect);
        if (correctCount != 1) throw new InvalidOperationException("A question must have exactly one correct option.");

        SubtopicId = subtopicId;
        QuestionText = questionText.Trim();
        Explanation = explanation?.Trim();
        ImageUrl = imageUrl?.Trim();
        Difficulty = difficulty;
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
    public int SubtopicId { get; private set; }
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

    public Subtopic Subtopic { get; private set; } = null!;
    private readonly List<QuestionOption> _options = new();
    public IReadOnlyCollection<QuestionOption> Options => _options.AsReadOnly();
    public ICollection<AttemptAnswer> AttemptAnswers { get; private set; } = new List<AttemptAnswer>();
    public ICollection<QuestionReport> Reports { get; private set; } = new List<QuestionReport>();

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
        ImageUrl = imageUrl?.Trim();
        Difficulty = difficulty;
        Year = year;
        Source = source?.Trim();
        ExamReference = examReference?.Trim() ?? string.Empty;
        HasDiagram = hasDiagram;
        DiagramDescription = diagramDescription?.Trim();
    }
}
