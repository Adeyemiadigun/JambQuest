using System.Text.Json.Serialization;

namespace JamQuest.Application.DTOs;

public record QuestionBankImportDto(
    string Book,
    string Author,
    int Part,
    [property: JsonPropertyName("part_title")] string PartTitle,
    List<QuestionBankChapterDto> Chapters,
    [property: JsonPropertyName("bonus_section")] QuestionBankChapterDto? BonusSection = null
);

public record QuestionBankChapterDto(
    int Chapter,
    string Title,
    List<QuestionBankQuestionDto> Questions
);

public record QuestionBankQuestionDto(
    [property: JsonPropertyName("question_number")] int QuestionNumber,
    [property: JsonPropertyName("exam_reference")] string ExamReference,
    string Question,
    [property: JsonPropertyName("has_diagram")] bool HasDiagram,
    Dictionary<string, string> Options,
    [property: JsonPropertyName("correct_answer")] string CorrectAnswer,
    string Explanation,
    [property: JsonPropertyName("diagram_description")] string? DiagramDescription,
    [property: JsonPropertyName("image_url")] string? ImageUrl = null
);
