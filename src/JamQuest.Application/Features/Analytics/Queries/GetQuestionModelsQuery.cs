namespace JamQuest.Application.Features.Analytics.Queries;

public record GetQuestionModelsQuery(int SubjectId) : IRequest<List<QuestionModelDto>>;

public class GetQuestionModelsQueryHandler : IRequestHandler<GetQuestionModelsQuery, List<QuestionModelDto>>
{
    private readonly IQuestionModelRepository _modelRepository;

    public GetQuestionModelsQueryHandler(IQuestionModelRepository modelRepository) =>
        _modelRepository = modelRepository;

    public async Task<List<QuestionModelDto>> Handle(GetQuestionModelsQuery query, CancellationToken ct)
    {
        var models = await _modelRepository.GetBySubjectIdAsync(query.SubjectId, ct);
        return models.Select(model => new QuestionModelDto(
            model.Id,
            model.ModelName,
            model.Description,
            model.TotalOccurrences,
            model.FirstYearSeen,
            model.LastYearSeen,
            model.AvgYearsBetween,
            model.DifficultyProfile)).ToList();
    }
}
