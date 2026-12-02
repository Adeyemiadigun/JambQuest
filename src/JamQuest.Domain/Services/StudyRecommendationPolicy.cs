namespace JamQuest.Domain.Services;

/// <summary>
/// Domain policy for weak-topic identification, study priority scoring, and
/// actionable study recommendations derived from student mastery and exam trends.
/// </summary>
public static class StudyRecommendationPolicy
{
    public const double MasteryThreshold = 60.0;

    public static bool IsWeakTopic(double accuracy) => accuracy < MasteryThreshold;

    public static double CalculateStudyPriority(
        double masteryScore,
        double recurrenceRate,
        int yearsSinceLastAppearance)
    {
        var overdueWeight = 1.0 + (Math.Min(yearsSinceLastAppearance, 5) * 0.1);
        return Math.Round((100 - masteryScore) * recurrenceRate * overdueWeight, 1);
    }

    public static string GetTopicStudyAdvice(string topicName, double masteryScore) =>
        masteryScore < MasteryThreshold
            ? $"Focus on {topicName}: {masteryScore:0}% mastery and recurring JAMB coverage."
            : $"Review {topicName}: {masteryScore:0}% mastery—use timed mixed-question drills.";

    public static string GetSkillPracticeAction(string skill, double accuracy) =>
        accuracy < MasteryThreshold
            ? skill == "Diagram Reading"
                ? "Practise graph interpretation and label/axis reading."
                : skill == "Calculations / Numbers"
                    ? "Practise timed calculations and unit-checking."
                    : "Review definitions and use active recall."
            : $"Maintain {skill.ToLowerInvariant()} performance with mixed practice.";
}
