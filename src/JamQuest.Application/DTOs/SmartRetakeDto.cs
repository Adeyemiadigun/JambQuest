namespace JamQuest.Application.DTOs;

public record CreateSmartRetakeRequest(
    int SourceAttemptId,
    int SubjectId,
    int? TopicId,
    int QuestionCount = 10,
    int TimeLimitMinutes = 30);

public record SmartRetakeItemDto(
    int QuestionId,
    string Role,
    int? SourceMistakeEntryId,
    string? VariationType);

public record SmartRetakeResponse(
    int AttemptId,
    int TotalQuestions,
    int TimeLimitMinutes,
    List<SmartRetakeItemDto> Items);
