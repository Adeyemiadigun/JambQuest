namespace JamQuest.Domain.Entities;

public class Subtopic
{
    private Subtopic() { } // EF Core

    public Subtopic(int topicId, string name, int orderIndex)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Subtopic name is required.", nameof(name));

        TopicId = topicId;
        Name = name.Trim();
        OrderIndex = orderIndex;
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int TopicId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int OrderIndex { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Topic Topic { get; private set; } = null!;
    public ICollection<Question> Questions { get; private set; } = new List<Question>();
    public ICollection<SubtopicMastery> Masteries { get; private set; } = new List<SubtopicMastery>();

    public void UpdateDetails(string name, int orderIndex)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Subtopic name is required.", nameof(name)) : name.Trim();
        OrderIndex = orderIndex;
    }
}
