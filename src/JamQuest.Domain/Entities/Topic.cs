namespace JamQuest.Domain.Entities;

public class Topic
{
    private Topic() { } // EF Core

    public Topic(int subjectId, string name, int orderIndex)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Topic name is required.", nameof(name));

        SubjectId = subjectId;
        Name = name.Trim();
        OrderIndex = orderIndex;
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int SubjectId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int OrderIndex { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Subject Subject { get; private set; } = null!;
    public ICollection<Question> Questions { get; private set; } = new List<Question>();
    public ICollection<TopicMastery> Masteries { get; private set; } = new List<TopicMastery>();

    public void UpdateDetails(string name, int orderIndex)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Topic name is required.", nameof(name)) : name.Trim();
        OrderIndex = orderIndex;
    }
}