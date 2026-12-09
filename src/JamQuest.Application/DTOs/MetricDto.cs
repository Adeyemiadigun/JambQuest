namespace JamQuest.Application.DTOs;

public record ScoreTrendDto(
    string Period,
    double AverageScore,
    int AttemptCount,
    int QuestionCount);

public record AttemptVolumeDto(
    string Period,
    int TotalAttempts,
    int Passed,
    int Failed);

public record AccuracyTrendDto(
    string Period,
    double Accuracy,
    int QuestionsAnswered,
    int CorrectAnswers);

public record StudyTimeDto(
    string Period,
    int TotalSeconds,
    int QuestionCount);

public record MasteryByTopicDto(
    int TopicId,
    string TopicName,
    int BestScore,
    int Attempts,
    bool Mastered);

public record MetricTrendResponse<T>(
    string Granularity,
    DateTime FromUtc,
    DateTime ToUtc,
    List<T> Buckets);

public record MasteryByTopicResponse(
    List<MasteryByTopicDto> Topics);
