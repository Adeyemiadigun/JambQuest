namespace JamQuest.Application.Features.Analytics.Queries;

public record GetHotTopicsQuery(int SubjectId, int Limit = 10) : IRequest<List<HotTopicDto>>;

public class GetHotTopicsQueryHandler : IRequestHandler<GetHotTopicsQuery, List<HotTopicDto>>
{
    private readonly ITopicTrendRepository _trendRepository;

    public GetHotTopicsQueryHandler(ITopicTrendRepository trendRepository)
    {
        _trendRepository = trendRepository;
    }

    public async Task<List<HotTopicDto>> Handle(GetHotTopicsQuery query, CancellationToken ct)
    {
        var trends = await _trendRepository.GetBySubjectIdAsync(query.SubjectId, ct);
        return trends
            .GroupBy(t => new { SubtopicId = t.SubtopicId, SubtopicName = t.Subtopic?.Name })
            .Select(g => new HotTopicDto(
                g.Key.SubtopicId ?? 0,
                g.Key.SubtopicName ?? "Unknown",
                g.Sum(t => t.QuestionCount),
                g.Average(t => t.RecurrenceRate),
                g.Max(t => t.ExamYear)
            ))
            .OrderByDescending(t => t.RecurrenceRate)
            .Take(query.Limit)
            .ToList();
    }
}
