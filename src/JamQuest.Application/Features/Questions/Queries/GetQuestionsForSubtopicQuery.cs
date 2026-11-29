namespace JamQuest.Application.Features.Questions.Queries;

public record GetQuestionsForSubtopicQuery(int SubtopicId, int Page = 1, int PageSize = 50) : IRequest<PagedResult<QuestionDto>>;

public class GetQuestionsForSubtopicQueryHandler : IRequestHandler<GetQuestionsForSubtopicQuery, PagedResult<QuestionDto>>
{
    private readonly IQuestionRepository _questionRepository;

    public GetQuestionsForSubtopicQueryHandler(IQuestionRepository questionRepository)
    {
        _questionRepository = questionRepository;
    }

    public Task<PagedResult<QuestionDto>> Handle(GetQuestionsForSubtopicQuery query, CancellationToken ct) =>
        _questionRepository.GetPagedBySubtopicIdAsync(query.SubtopicId, query.Page, query.PageSize, ct);
}
