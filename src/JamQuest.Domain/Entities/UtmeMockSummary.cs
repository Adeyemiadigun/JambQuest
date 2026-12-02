namespace JamQuest.Domain.Entities;

public class UtmeMockSummary
{
    private UtmeMockSummary() { SubjectBreakdownJson = "[]"; }

    public UtmeMockSummary(int attemptId, int userId, int? targetCutoff)
    {
        if (attemptId <= 0) throw new ArgumentOutOfRangeException(nameof(attemptId));
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        if (targetCutoff is < 0 or > 400) throw new ArgumentOutOfRangeException(nameof(targetCutoff));

        AttemptId = attemptId;
        UserId = userId;
        TargetCutoff = targetCutoff;
        CutoffStatus = targetCutoff.HasValue ? "below_target" : "not_set";
        SubjectBreakdownJson = "[]";
        CompletedAt = null;
    }

    public int Id { get; private set; }
    public int AttemptId { get; private set; }
    public int UserId { get; private set; }
    public int? TargetCutoff { get; private set; }
    public double ProjectedScore { get; private set; }
    public double GapToCutoff { get; private set; }
    public string CutoffStatus { get; private set; } = "below_target";
    public double? First30Accuracy { get; private set; }
    public double? Last30Accuracy { get; private set; }
    public double? AccuracyDrop { get; private set; }
    public string FatigueLevel { get; private set; } = "none";
    public int TimedAnswerCount { get; private set; }
    public string SubjectBreakdownJson { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public Attempt Attempt { get; private set; } = null!;
    public User User { get; private set; } = null!;

    public void Complete(
        double projectedScore,
        double? first30Accuracy,
        double? last30Accuracy,
        int timedAnswerCount,
        string subjectBreakdownJson,
        DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc) throw new ArgumentException("UTC timestamp required.", nameof(utcNow));

        ProjectedScore = Math.Round(projectedScore, 1);
        First30Accuracy = first30Accuracy is null ? null : Math.Round(first30Accuracy.Value, 1);
        Last30Accuracy = last30Accuracy is null ? null : Math.Round(last30Accuracy.Value, 1);
        AccuracyDrop = first30Accuracy.HasValue && last30Accuracy.HasValue
            ? Math.Round(first30Accuracy.Value - last30Accuracy.Value, 1)
            : null;
        TimedAnswerCount = timedAnswerCount;

        FatigueLevel = AccuracyDrop switch
        {
            null => "none",
            < 5 => "none",
            < 10 => "mild",
            <= 20 => "moderate",
            _ => "severe"
        };

        if (TargetCutoff.HasValue)
        {
            GapToCutoff = Math.Round(TargetCutoff.Value - ProjectedScore, 1);
            CutoffStatus = ProjectedScore >= TargetCutoff.Value
                ? "on_track"
                : GapToCutoff <= 20
                    ? "at_risk"
                    : "below_target";
        }
        else
        {
            GapToCutoff = 0;
            CutoffStatus = "not_set";
        }

        SubjectBreakdownJson = subjectBreakdownJson;
        CompletedAt = utcNow;
    }
}
