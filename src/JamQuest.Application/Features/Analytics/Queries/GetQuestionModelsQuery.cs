namespace JamQuest.Application.Features.Analytics.Queries;

public record GetQuestionModelsQuery(int SubjectId, int Page = 1, int PageSize = 20) : IRequest<PagedResult<QuestionModelDto>>;

public class GetQuestionModelsQueryHandler : IRequestHandler<GetQuestionModelsQuery, PagedResult<QuestionModelDto>>
{
    private readonly IQuestionModelRepository _modelRepository;

    public GetQuestionModelsQueryHandler(IQuestionModelRepository modelRepository) =>
        _modelRepository = modelRepository;

    public Task<PagedResult<QuestionModelDto>> Handle(GetQuestionModelsQuery query, CancellationToken ct) =>
        _modelRepository.GetPagedBySubjectIdAsync(query.SubjectId, query.Page, query.PageSize, ct);
}
