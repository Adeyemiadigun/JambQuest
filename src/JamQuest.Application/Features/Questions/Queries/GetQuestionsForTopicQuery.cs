namespace JamQuest.Application.Features.Questions.Queries;

public record GetQuestionsForTopicQuery(int TopicId, int Page = 1, int PageSize = 50) : IRequest<PagedResult<QuestionDto>>;

public class GetQuestionsForTopicQueryHandler : IRequestHandler<GetQuestionsForTopicQuery, PagedResult<QuestionDto>>
{
    private readonly IQuestionRepository _questionRepository;

    public GetQuestionsForTopicQueryHandler(IQuestionRepository questionRepository)
    {
        _questionRepository = questionRepository;
    }

    public Task<PagedResult<QuestionDto>> Handle(GetQuestionsForTopicQuery query, CancellationToken ct) =>
        _questionRepository.GetPagedByTopicIdAsync(query.TopicId, query.Page, query.PageSize, ct);
}