namespace JamQuest.Domain.Entities;

public class QuestionModel
{
    private QuestionModel() { } // EF Core

    public QuestionModel(int subjectId, string modelName, string description, int firstYearSeen, int lastYearSeen, double avgYearsBetween, string difficultyProfile)
    {
        if (subjectId <= 0) throw new ArgumentException("Subject ID is required.", nameof(subjectId));
        if (string.IsNullOrWhiteSpace(modelName)) throw new ArgumentException("Model name is required.", nameof(modelName));

        SubjectId = subjectId;
        ModelName = modelName.Trim();
        Description = description?.Trim();
        FirstYearSeen = firstYearSeen;
        LastYearSeen = lastYearSeen;
        AvgYearsBetween = avgYearsBetween;
        DifficultyProfile = difficultyProfile?.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int SubjectId { get; private set; }
    public string ModelName { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int TotalOccurrences { get; private set; }
    public int FirstYearSeen { get; private set; }
    public int LastYearSeen { get; private set; }
    public double AvgYearsBetween { get; private set; }
    public string? DifficultyProfile { get; private set; } // JSON distribution
    public DateTime CreatedAt { get; private set; }

    public Subject Subject { get; private set; } = null!;
    public ICollection<QuestionModelInstance> Instances { get; private set; } = new List<QuestionModelInstance>();

    public void UpdateStats(int totalOccurrences, int firstYear, int lastYear, double avgYearsBetween, string? difficultyProfile)
    {
        TotalOccurrences = totalOccurrences;
        FirstYearSeen = firstYear;
        LastYearSeen = lastYear;
        AvgYearsBetween = avgYearsBetween;
        DifficultyProfile = difficultyProfile?.Trim();
    }
}
