namespace JamQuest.Domain.Entities;

public class TopicTrend
{
    private TopicTrend() { } // EF Core

    public TopicTrend(int subjectId, int topicId, int examYear, int questionCount, double recurrenceRate)
    {
        SubjectId = subjectId;
        TopicId = topicId;
        ExamYear = examYear;
        QuestionCount = questionCount;
        RecurrenceRate = recurrenceRate;
        ComputedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int SubjectId { get; private set; }
    public int TopicId { get; private set; }
    public int ExamYear { get; private set; }
    public int QuestionCount { get; private set; }
    public double RecurrenceRate { get; private set; } // % of years this topic appears
    public DateTime ComputedAt { get; private set; }

    public Subject Subject { get; private set; } = null!;
    public Topic Topic { get; private set; } = null!;
}