namespace JamQuest.Application.DTOs;

public record SubmitAnswer(int QuestionId, int? SelectedOptionId);
public record StartAttemptRequest(int SubjectId, int? SubtopicId, int TimeLimitMinutes, int? QuestionCount = null);
public record StartAttemptResponse(int AttemptId, int TotalQuestions, int TimeLimitMinutes);
public record SubmitAttemptResponse(
    int AttemptId,
    int Score,
    int TotalQuestions,
    double Percentage,
    bool Passed,
    List<QuestionResult> Results,
    List<string> WeakTopics
);
public record QuestionResult(
    int QuestionId,
    string QuestionText,
    int? SelectedOptionId,
    int CorrectOptionId,
    bool IsCorrect,
    string? Explanation,
    string SubtopicName
);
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
public record MasteryItem(int SubtopicId, string SubtopicName, int BestScore, int Attempts, bool Mastered);
public record DashboardDto(
    int CurrentStreak,
    int LongestStreak,
    int TotalAttempts,
    double AverageScore,
    List<MasteryItem> Masteries,
    List<string> WeakTopics
);
public record StudyNoteDto(int SubtopicId, string Title, string Content, string? KeyConcepts, string? KeyFormulas, string? WorkedExample, string? VideoUrl);
