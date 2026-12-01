namespace JamQuest.Application.DTOs;

public record AdminQuestionSummaryDto(
    int Id,
    string QuestionText,
    string ExamReference,
    int? Year,
    bool HasDiagram,
    string? ImageUrl,
    string Subject,
    string Topic,
    string Subtopic);
