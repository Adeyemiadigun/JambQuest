namespace JamQuest.Application.DTOs;

public record SubmitAnswer(int QuestionId, int? SelectedOptionId, int TimeTakenSeconds = 0);
public record StartAttemptRequest(
    int SubjectId,
    int? TopicId,
    int TimeLimitMinutes,
    int? QuestionCount = null,
    bool AttemptAll = false,
    bool IncludePreviouslyAttempted = true);
public record StartAttemptResponse(int AttemptId, int TotalQuestions, int TimeLimitMinutes);
public record SubmitAttemptResponse(
    int AttemptId,
    int Score,
    int TotalQuestions,
    double Percentage,
    bool Passed,
    List<QuestionResult> Results,
    List<string> WeakTopics,
    List<AttemptTimingSummaryDto> TimingDiagnostics,
    List<TopStudyActionDto> TopStudyActions,
    List<QuestionSkillMetricDto> QuestionTypeMetrics,
    bool RecommendSmartRetake,
    int NewMistakesCount,
    int UpdatedMistakesCount,
    int ResolvedMistakesCount,
    UtmeMockSummaryDto? MockSummary = null
);
public record QuestionResult(
    int QuestionId,
    string QuestionText,
    int? SelectedOptionId,
    int CorrectOptionId,
    bool IsCorrect,
    string? Explanation,
    string TopicName,
    int TimeTakenSeconds,
    string? SpeedAccuracyDiagnosis,
    string? PracticeAction);
public record AttemptDetail(
    int Id,
    int Score,
    int TotalQuestions,
    double Percentage,
    bool Passed,
    DateTime StartedAt,
    DateTime? CompletedAt,
    List<QuestionResult> Results
);
public record MasteryItem(int TopicId, string TopicName, int BestScore, int Attempts, bool Mastered);
public record DashboardDto(
    int CurrentStreak,
    int LongestStreak,
    int TotalAttempts,
    double AverageScore,
    List<MasteryItem> Masteries,
    List<string> WeakTopics,
    List<SubjectMetricDto> Subjects,
    List<TopicMetricDto> Topics,
    List<TopStudyActionDto> TopStudyActions,
    List<QuestionSkillMetricDto> QuestionTypeMetrics,
    List<WeakFoundationDto>? WeakFoundations = null,
    ErrorTaxonomyDto? ErrorTaxonomy = null
);
public record StudyNoteDto(int TopicId, string Title, string Content, string? KeyConcepts, string? KeyFormulas, string? WorkedExample, string? VideoUrl, string Status, int? AiGrade, string? AiGradeBreakdownJson, string? SuggestedVideosJson, string? SuggestedSearchQuery, bool IsAiGenerated);

public record QuestionPoolAvailabilityDto(
    int SubjectId,
    int? TopicId,
    int TotalQuestions,
    int PreviouslyAnsweredQuestions,
    int UnseenQuestions,
    bool AllQuestionsAnswered);

public record AttemptHistoryItemDto(
    int AttemptId,
    int SubjectId,
    string SubjectName,
    int? TopicId,
    string? TopicName,
    string Scope,
    int Score,
    int TotalQuestions,
    double Percentage,
    DateTime StartedAt,
    DateTime? CompletedAt,
    int TimeSpentSeconds);

public record SubjectMetricDto(
    int? SubjectId,
    string SubjectName,
    int CompletedAttempts,
    double AverageScore);

public record TopicMetricDto(
    int TopicId,
    string TopicName,
    int CompletedAttempts,
    int QuestionsAnswered,
    int CorrectAnswers,
    double Accuracy,
    int BestScore,
    bool Mastered);

public record MetricsDto(
    int CurrentStreak,
    int LongestStreak,
    int TotalAttempts,
    double AverageScore,
    List<SubjectMetricDto> Subjects,
    List<TopicMetricDto> Topics,
    List<string> WeakTopics,
    List<TopStudyActionDto> TopStudyActions,
    List<QuestionSkillMetricDto> QuestionTypeMetrics);

public record AttemptTimingSummaryDto(
    string Category,
    int QuestionCount,
    string Diagnosis,
    string PracticeAction);

public record TopStudyActionDto(
    int Rank,
    int TopicId,
    string TopicName,
    int MasteryScore,
    double TopicRecurrenceRate,
    int YearsSinceLastAppearance,
    double PriorityScore,
    string TeacherAdvice);

public record QuestionSkillMetricDto(
    string SkillType,
    int QuestionsAnswered,
    int CorrectAnswers,
    double Accuracy,
    string PracticeAction);
