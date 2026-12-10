namespace JamQuest.Application.DTOs;

/// <summary>
/// Sort keys accepted by the admin roster. Kept next to the DTO so the API, the
/// validator and the repository cannot drift apart.
/// </summary>
public static class AdminStudentSort
{
    public const string LastActive = "lastActive";
    public const string Joined = "joined";
    public const string Attempts = "attempts";
    public const string StudyMinutes = "studyMinutes";
    public const string AverageScore = "avgScore";
    public const string Streak = "streak";

    public static IReadOnlyList<string> All { get; } =
        [LastActive, Joined, Attempts, StudyMinutes, AverageScore, Streak];

    public static bool IsValid(string? sort) =>
        !string.IsNullOrWhiteSpace(sort) && All.Contains(sort, StringComparer.Ordinal);
}

public static class AdminStudentDirection
{
    public const string Ascending = "asc";
    public const string Descending = "desc";

    public static bool IsValid(string? direction) =>
        direction is Ascending or Descending;
}

/// <summary>Roster filter. Defaults mirror the query defaults so a bare GET works.</summary>
public record AdminStudentRosterFilter(
    string? Search = null,
    string Status = StudentActivityStatus.All,
    string Sort = AdminStudentSort.LastActive,
    string Direction = AdminStudentDirection.Descending,
    int Page = 1,
    int PageSize = 25);

/// <summary>
/// Aggregates are over completed attempts only: an abandoned attempt says nothing
/// about study time or score, and counting it would inflate activity.
/// </summary>
public record AdminStudentRowDto(
    int UserId,
    string Email,
    DateTime JoinedAt,
    DateTime? LastActiveAt,
    DateTime? LastAttemptAt,
    bool IsActive,
    string Status,
    int AttemptCount,
    int PracticeCount,
    int MockCount,
    int StudyMinutes,
    double AverageScorePercentage,
    double PassRate,
    int CurrentStreak,
    int LongestStreak);

public record AdminStudentProfileDto(
    int UserId,
    string Email,
    DateTime JoinedAt,
    DateTime? LastActiveAt,
    bool IsActive,
    string Status,
    int CurrentStreak,
    int LongestStreak);

public record AdminStudentTotalsDto(
    int AttemptCount,
    int StudyMinutes,
    double AverageScorePercentage,
    double PassRate,
    int QuestionsAnswered,
    double Accuracy,
    int MocksCompleted);

/// <summary>
/// Per-subject figures for one student. <paramref name="TotalTopics"/> is the whole
/// subject syllabus, so 4/18 reads as coverage rather than 4/4.
/// </summary>
public record AdminStudentSubjectDto(
    int SubjectId,
    string SubjectName,
    int AttemptCount,
    int QuestionsAnswered,
    double Accuracy,
    double AverageScorePercentage,
    int MasteredTopics,
    int TotalTopics);

public record AdminStudentAttemptDto(
    int AttemptId,
    DateTime? CompletedAt,
    string AttemptType,
    string? SubjectName,
    string? TopicName,
    int Score,
    int TotalQuestions,
    double Percentage,
    bool Passed,
    int TimeSpentSeconds);

public record AdminStudentMockDto(
    int AttemptId,
    DateTime? CompletedAt,
    double ProjectedScore,
    int? TargetCutoff,
    string CutoffStatus,
    string FatigueLevel);

public record AdminStudentSummaryDto(
    AdminStudentProfileDto Profile,
    AdminStudentTotalsDto Totals,
    List<AdminStudentSubjectDto> Subjects,
    List<AdminStudentAttemptDto> RecentAttempts,
    List<AdminStudentMockDto> Mocks,
    ErrorTaxonomyDto ErrorTaxonomy,
    List<ScoreTrendDto> ScoreTrend,
    List<StudyTimeDto> StudyTime,
    DateTime FromUtc,
    DateTime ToUtc);

/// <summary>
/// One day in the engagement series. <paramref name="AttemptingStudents"/> comes from
/// completed attempts, not from last-seen: <see cref="JamQuest.Domain.Entities.User.LastActiveAt"/>
/// only holds the latest heartbeat, so it cannot reconstruct past days.
/// </summary>
public record AdminStudentEngagementDayDto(
    string Date,
    int AttemptingStudents,
    int Attempts,
    int StudyMinutes);

public record AdminStudentEngagementDto(
    int Days,
    DateTime GeneratedAtUtc,
    int TotalStudents,
    int ActiveToday,
    int ActiveLast7,
    int ActiveLast30,
    int NewLast7,
    int NewLast30,
    int AttemptsLast7,
    int StudyMinutesLast7,
    int MedianStudyMinutesPerActiveStudent,
    int InactiveOver7Days,
    int NeverActive,
    List<AdminStudentEngagementDayDto> Daily);
