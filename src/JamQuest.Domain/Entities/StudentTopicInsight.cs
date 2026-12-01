namespace JamQuest.Domain.Entities;

public class StudentTopicInsight
{
    private StudentTopicInsight() { } // EF Core

    public StudentTopicInsight(int userId, int topicId, int masteryScore, double topicRecurrenceRate, int yearsSinceLastAppearance, double predictedLikelihoodNextExam, string recommendedFocus)
    {
        UserId = userId;
        TopicId = topicId;
        MasteryScore = masteryScore;
        TopicRecurrenceRate = topicRecurrenceRate;
        YearsSinceLastAppearance = yearsSinceLastAppearance;
        PredictedLikelihoodNextExam = predictedLikelihoodNextExam;
        RecommendedFocus = recommendedFocus?.Trim() ?? string.Empty;
        UpdatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int TopicId { get; private set; }
    public int MasteryScore { get; private set; }
    public double TopicRecurrenceRate { get; private set; }
    public int YearsSinceLastAppearance { get; private set; }
    public double PredictedLikelihoodNextExam { get; private set; } // 0-1
    public string RecommendedFocus { get; private set; } = string.Empty;
    public DateTime UpdatedAt { get; private set; }

    public User User { get; private set; } = null!;
    public Topic Topic { get; private set; } = null!;

    public void UpdateInsight(int masteryScore, double topicRecurrenceRate, int yearsSinceLastAppearance, double predictedLikelihood, string recommendedFocus)
    {
        MasteryScore = masteryScore;
        TopicRecurrenceRate = topicRecurrenceRate;
        YearsSinceLastAppearance = yearsSinceLastAppearance;
        PredictedLikelihoodNextExam = predictedLikelihood;
        RecommendedFocus = recommendedFocus?.Trim() ?? string.Empty;
        UpdatedAt = DateTime.UtcNow;
    }
}
