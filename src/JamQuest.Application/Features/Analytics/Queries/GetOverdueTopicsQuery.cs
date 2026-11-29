namespace JamQuest.Application.Features.Analytics.Queries;

public record GetOverdueTopicsQuery(int SubjectId, int Limit = 10) : IRequest<List<OverdueTopicDto>>;

public class GetOverdueTopicsQueryHandler : IRequestHandler<GetOverdueTopicsQuery, List<OverdueTopicDto>>
{
    private readonly ITopicTrendRepository _trendRepository;
    private readonly int _currentYear = DateTime.UtcNow.Year;

    public GetOverdueTopicsQueryHandler(ITopicTrendRepository trendRepository)
    {
        _trendRepository = trendRepository;
    }

    public async Task<List<OverdueTopicDto>> Handle(GetOverdueTopicsQuery query, CancellationToken ct)
    {
        var trends = await _trendRepository.GetBySubjectIdAsync(query.SubjectId, ct);
        var allYears = trends.Select(t => t.ExamYear).Distinct().OrderBy(y => y).ToList();
        var maxYear = allYears.LastOrDefault();

        return trends
            .GroupBy(t => new { SubtopicId = t.SubtopicId, SubtopicName = t.Subtopic?.Name })
            .Select(g => new OverdueTopicDto(
                g.Key.SubtopicId ?? 0,
                g.Key.SubtopicName ?? "Unknown",
                g.Sum(t => t.QuestionCount),
                maxYear - g.Max(t => t.ExamYear)
            ))
            .Where(t => t.YearsSinceLastAppearance >= 2)
            .OrderByDescending(t => t.YearsSinceLastAppearance)
            .Take(query.Limit)
            .ToList();
    }
}
