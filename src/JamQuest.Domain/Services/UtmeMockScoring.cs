namespace JamQuest.Domain.Services;

public readonly record struct SubjectPerformance(int SubjectId, string SubjectName, int Correct, int Total);

public readonly record struct SubjectScore(
    int SubjectId,
    string SubjectName,
    int Correct,
    int Total,
    double Percentage,
    double ProjectedContribution);

/// <summary>
/// UTME mock scoring rules: English carries 60 of the canonical 180 questions,
/// each other subject carries 40, and per-subject accuracy is weighted into a
/// projected /400. The projection is an estimate derived from mock performance.
/// <para>
/// A mock is only full length when the bank can supply all four subjects. When it
/// cannot, the planner shrinks each section to the questions that actually exist
/// and <see cref="RecommendedTimeLimitMinutes"/> scales the clock down with it, so a
/// student always faces a proportional, time-pressured paper.
/// </para>
/// </summary>
public static class UtmeMockScoring
{
    public const int TotalQuestions = EnglishQuestions + (3 * ScienceQuestions);
    public const int EnglishQuestions = 60;
    public const int ScienceQuestions = 40;
    public const int MaxProjectedScore = 400;
    public const int FatigueWindowMinutes = 30;

    /// <summary>The 120-minute clock JAMB allows for the canonical 180 questions.</summary>
    public const int FullMockTimeLimitMinutes = 120;

    /// <summary>Never hand a student a shorter clock than this, however small the paper.</summary>
    public const int MinimumMockTimeLimitMinutes = 30;

    /// <summary>A subject that cannot field at least this many distinct questions is not mockable.</summary>
    public const int MinimumQuestionsPerSubject = 10;

    public static int QuestionsFor(bool isEnglish) =>
        isEnglish ? EnglishQuestions : ScienceQuestions;

    /// <summary>
    /// The clock for a paper of <paramref name="totalQuestions"/>, keeping JAMB's
    /// 120-minutes-per-180-questions ratio. 180 -> 120, 140 -> 94, 80 -> 54.
    /// </summary>
    public static int RecommendedTimeLimitMinutes(int totalQuestions)
    {
        if (totalQuestions <= 0) return MinimumMockTimeLimitMinutes;

        var scaled = (int)Math.Ceiling(
            totalQuestions * (double)FullMockTimeLimitMinutes / TotalQuestions);

        return Math.Max(scaled, MinimumMockTimeLimitMinutes);
    }

    /// <summary>
    /// How many questions a subject contributes: its nominal share, capped by the
    /// distinct questions the bank holds for it.
    /// </summary>
    public static int PlannedSubjectQuestions(bool isEnglish, int availableQuestions) =>
        Math.Min(QuestionsFor(isEnglish), Math.Max(availableQuestions, 0));

    public static bool IsFullMock(int subjectCount, int totalQuestions) =>
        subjectCount >= 4 && totalQuestions >= TotalQuestions;

    public static List<SubjectScore> Project(IEnumerable<SubjectPerformance> subjects)
    {
        var listed = subjects.Where(s => s.Total > 0).ToList();
        var actualTotal = listed.Sum(s => s.Total);
        if (actualTotal == 0) return [];

        return listed
            .Select(s =>
            {
                var percentage = Math.Round(s.Correct * 100.0 / s.Total, 1);
                var weight = (double)s.Total / actualTotal;
                var contribution = Math.Round(percentage * weight * 4, 1);
                return new SubjectScore(s.SubjectId, s.SubjectName, s.Correct, s.Total, percentage, contribution);
            })
            .ToList();
    }

    public static double TotalProjected(IEnumerable<SubjectScore> scores)
    {
        var list = scores.ToList();
        var totalQuestions = list.Sum(s => s.Total);
        if (totalQuestions == 0) return 0;

        // Total accuracy scaled to /400 matches the subject-weighted sum for the
        // canonical 60/40/40/40 distribution without accumulating rounding drift.
        return Math.Round(list.Sum(s => s.Correct) * 100.0 / totalQuestions * 4, 1);
    }

    /// <summary>
    /// Accuracy over the first and final 30-minute elapsed windows. Callers must
    /// pass answers in the order they were finished, with cumulative elapsed seconds.
    /// Answers without positive timing are excluded before calling this.
    /// </summary>
    public static (double? First30Accuracy, double? Last30Accuracy) FatigueWindows(
        IEnumerable<(int ElapsedSeconds, bool IsCorrect)> timedAnswers,
        int timeLimitMinutes)
    {
        var answers = timedAnswers.OrderBy(a => a.ElapsedSeconds).ToList();
        var windowSeconds = FatigueWindowMinutes * 60;
        var lastWindowStart = Math.Max(0, (timeLimitMinutes * 60) - windowSeconds);

        var firstWindow = answers.Where(a => a.ElapsedSeconds <= windowSeconds).ToList();
        var lastWindow = answers.Where(a => a.ElapsedSeconds >= lastWindowStart).ToList();

        return (Accuracy(firstWindow), Accuracy(lastWindow));

        static double? Accuracy(List<(int ElapsedSeconds, bool IsCorrect)> window) =>
            window.Count == 0
                ? null
                : Math.Round(window.Count(a => a.IsCorrect) * 100.0 / window.Count, 1);
    }

    public static string GetFatigueDiagnosis(string fatigueLevel) => fatigueLevel switch
    {
        "none" => "Your accuracy held steady across the mock, so fatigue is not limiting your score yet.",
        "mild" => "Your accuracy dipped slightly in the final 30 minutes. Take short mental breaks between subjects.",
        "moderate" => "Your accuracy dropped noticeably late in the mock. Build stamina with timed two-hour practice blocks.",
        "severe" => "Your accuracy collapsed in the final 30 minutes. Practise full-length timed mocks and rest before exam day.",
        _ => "Not enough timed answers were submitted to assess exam fatigue."
    };
}
