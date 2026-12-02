namespace JamQuest.Application.DTOs;

public record StartUtmeMockRequest(
    List<int> SubjectIds,
    int? TargetCutoff,
    int TimeLimitMinutes = 120,
    int? Seed = null);

public record MockSubjectCountDto(int SubjectId, string SubjectName, int QuestionCount);

public record StartUtmeMockResponse(
    int AttemptId,
    int TotalQuestions,
    int TimeLimitMinutes,
    List<MockSubjectCountDto> SubjectCounts,
    int? TargetCutoff);

public record UtmeMockSubjectBreakdownDto(
    int SubjectId,
    string SubjectName,
    int Correct,
    int Total,
    double Percentage,
    double ProjectedContribution);

public record UtmeMockSummaryDto(
    int AttemptId,
    int? TargetCutoff,
    double ProjectedScore,
    double GapToCutoff,
    string CutoffStatus,
    double? First30Accuracy,
    double? Last30Accuracy,
    double? AccuracyDrop,
    string FatigueLevel,
    int TimedAnswerCount,
    List<UtmeMockSubjectBreakdownDto> SubjectBreakdown,
    DateTime? CompletedAt,
    string Diagnosis = "")
{
    public const string ProjectionDisclaimer =
        "Projected score is an estimate from mock performance, not an official JAMB UTME score.";
}
