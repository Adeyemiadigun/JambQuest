namespace JamQuest.Application.DTOs;

public record TopicTrendDto(int TopicId, string TopicName, int? SubtopicId, string? SubtopicName, List<YearlyTrendDto> YearlyTrends);
public record YearlyTrendDto(int Year, int QuestionCount, double RecurrenceRate);
public record HotTopicDto(int SubtopicId, string SubtopicName, int TotalQuestions, double RecurrenceRate, int LastYearSeen);
public record OverdueTopicDto(int SubtopicId, string SubtopicName, int TotalQuestions, int YearsSinceLastAppearance);
public record QuestionModelDto(int Id, string ModelName, string? Description, int TotalOccurrences, int FirstYearSeen, int LastYearSeen, double AvgYearsBetween, string? DifficultyProfile);
public record ExamBlueprintDto(int SubjectId, string SubjectName, List<TopicBlueprintDto> Topics);
public record TopicBlueprintDto(int TopicId, string TopicName, double RecurrenceRate, int AvgQuestionsPerYear, bool IsHot, bool IsOverdue);
