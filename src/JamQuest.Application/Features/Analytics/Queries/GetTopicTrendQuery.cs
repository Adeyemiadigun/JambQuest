namespace JamQuest.Application.Features.Analytics.Queries;

public record GetTopicTrendQuery(int SubjectId) : IRequest<List<TopicTrendDto>>;

public class GetTopicTrendQueryHandler : IRequestHandler<GetTopicTrendQuery, List<TopicTrendDto>>
{
    private readonly ITopicTrendRepository _trendRepository;
    private readonly ISubjectRepository _subjectRepository;

    public GetTopicTrendQueryHandler(ITopicTrendRepository trendRepository, ISubjectRepository subjectRepository)
    {
        _trendRepository = trendRepository;
        _subjectRepository = subjectRepository;
    }

    public async Task<List<TopicTrendDto>> Handle(GetTopicTrendQuery query, CancellationToken ct)
    {
        var subject = await _subjectRepository.GetByIdAsync(query.SubjectId, ct);
        if (subject is null) throw new EntityNotFoundException("Subject", query.SubjectId);

        var trends = await _trendRepository.GetBySubjectIdAsync(query.SubjectId, ct);
        return trends
            .GroupBy(t => new { TopicId = t.TopicId, TopicName = t.Topic.Name, SubtopicId = t.SubtopicId, SubtopicName = t.Subtopic?.Name })
            .Select(g => new TopicTrendDto(
                g.Key.TopicId,
                g.Key.TopicName,
                g.Key.SubtopicId,
                g.Key.SubtopicName,
                g.OrderBy(t => t.ExamYear).Select(t => new YearlyTrendDto(t.ExamYear, t.QuestionCount, t.RecurrenceRate)).ToList()
            ))
            .ToList();
    }
}
