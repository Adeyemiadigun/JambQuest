namespace JamQuest.Application.DTOs;

public record TopicTrendDto(int TopicId, string TopicName, List<YearlyTrendDto> YearlyTrends);
public record YearlyTrendDto(int Year, int QuestionCount, double RecurrenceRate);
public record HotTopicDto(int TopicId, string TopicName, int TotalQuestions, double RecurrenceRate, int LastYearSeen);
public record OverdueTopicDto(int TopicId, string TopicName, int TotalQuestions, int YearsSinceLastAppearance);
public record QuestionModelDto(int Id, string ModelName, string? Description, int TotalOccurrences, int FirstYearSeen, int LastYearSeen, double AvgYearsBetween, string? DifficultyProfile);
public record ReportQuestionRequest(string Reason, string? Description);