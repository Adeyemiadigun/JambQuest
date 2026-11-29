namespace JamQuest.Application.DTOs;

public record QuestionDto(
    int Id,
    string QuestionText,
    string? Explanation,
    string? ImageUrl,
    string Difficulty,
    int? Year,
    string? ExamReference,
    bool HasDiagram,
    string? DiagramDescription,
    List<QuestionOptionDto> Options
);

public record QuestionOptionDto(int Id, string OptionLetter, string OptionText);
// NOTE: IsCorrect is intentionally NOT sent to the client.
