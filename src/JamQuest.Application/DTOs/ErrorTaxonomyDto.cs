namespace JamQuest.Application.DTOs;

public record TagAnswerErrorRequest(string Category);

public record AnswerErrorTagDto(int AttemptId, int QuestionId, string Category, DateTime TaggedAt);

public record ErrorCategoryShareDto(
    string Category,
    string Label,
    int TaggedMisses,
    double Share,
    string Advice);

public record ErrorTaxonomyDto(
    int TotalTaggedMisses,
    bool HasSufficientData,
    ErrorCategoryShareDto? TopCategory,
    List<ErrorCategoryShareDto> Categories);
