namespace JamQuest.Application.Features.Questions.Queries;

public record LookupAdminQuestionsQuery(
    string? ExamReference,
    string? SearchText,
    int Limit = 20) : IRequest<List<AdminQuestionSummaryDto>>;

public class LookupAdminQuestionsQueryHandler : IRequestHandler<LookupAdminQuestionsQuery, List<AdminQuestionSummaryDto>>
{
    private readonly IQuestionRepository _questionRepository;

    public LookupAdminQuestionsQueryHandler(IQuestionRepository questionRepository) =>
        _questionRepository = questionRepository;

    public Task<List<AdminQuestionSummaryDto>> Handle(LookupAdminQuestionsQuery query, CancellationToken ct)
    {
        var hasExamReference = !string.IsNullOrWhiteSpace(query.ExamReference);
        var hasSearchText = !string.IsNullOrWhiteSpace(query.SearchText);

        if (!hasExamReference && !hasSearchText)
            throw new BusinessRuleViolationException(
                "MissingLookupFilter",
                "Provide examReference or search text to look up questions.");

        var limit = Math.Clamp(query.Limit, 1, 100);

        return _questionRepository.SearchForAdminAsync(
            hasExamReference ? query.ExamReference!.Trim() : null,
            hasSearchText ? query.SearchText!.Trim() : null,
            limit,
            ct);
    }
}
