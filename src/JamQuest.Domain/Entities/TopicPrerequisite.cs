namespace JamQuest.Domain.Entities;

public class TopicPrerequisite
{
    private TopicPrerequisite() { }

    public TopicPrerequisite(int topicId, int prerequisiteTopicId, int strength = 3)
    {
        if (topicId <= 0) throw new ArgumentOutOfRangeException(nameof(topicId));
        if (prerequisiteTopicId <= 0) throw new ArgumentOutOfRangeException(nameof(prerequisiteTopicId));
        if (topicId == prerequisiteTopicId) throw new ArgumentException("A topic cannot be its own prerequisite.");
        if (strength is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(strength));

        TopicId = topicId;
        PrerequisiteTopicId = prerequisiteTopicId;
        Strength = strength;
    }

    public int Id { get; private set; }
    public int TopicId { get; private set; }
    public int PrerequisiteTopicId { get; private set; }
    public int Strength { get; private set; }

    public Topic Topic { get; private set; } = null!;
    public Topic PrerequisiteTopic { get; private set; } = null!;
}
