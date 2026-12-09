namespace JamQuest.Application.Features.Analytics.Queries;

public record GetScoreTrendQuery(
    int UserId,
    int? SubjectId = null,
    int? TopicId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string Granularity = "day",
    string AttemptType = "practice",
    string Outcome = "all") : IRequest<MetricTrendResponse<ScoreTrendDto>>;

public class GetScoreTrendQueryHandler : IRequestHandler<GetScoreTrendQuery, MetricTrendResponse<ScoreTrendDto>>
{
    private readonly IAttemptRepository _attemptRepository;
    private readonly ISubjectRepository _subjectRepository;

    public GetScoreTrendQueryHandler(IAttemptRepository attemptRepository, ISubjectRepository subjectRepository)
    {
        _attemptRepository = attemptRepository;
        _subjectRepository = subjectRepository;
    }

    public async Task<MetricTrendResponse<ScoreTrendDto>> Handle(GetScoreTrendQuery query, CancellationToken ct)
    {
        if (query.TopicId is int topicId)
        {
            if (query.SubjectId is not int subjectId)
                throw new BusinessRuleViolationException("InvalidFilter", "SubjectId is required when TopicId is supplied.");

            if (!await _subjectRepository.TopicBelongsToSubjectAsync(subjectId, topicId, ct))
            {
                throw new BusinessRuleViolationException(
                    "InvalidTopic",
                    $"Topic {topicId} does not belong to subject {subjectId}.");
            }
        }

        if (!new[] { "day", "week", "month" }.Contains(query.Granularity))
            throw new BusinessRuleViolationException("InvalidGranularity", "Granularity must be day, week, or month.");

        if (!new[] { "practice", "mock", "all" }.Contains(query.AttemptType))
            throw new BusinessRuleViolationException("InvalidAttemptType", "AttemptType must be practice, mock, or all.");

        if (!new[] { "passed", "failed", "all" }.Contains(query.Outcome))
            throw new BusinessRuleViolationException("InvalidOutcome", "Outcome must be passed, failed, or all.");

        var (fromUtc, toUtc) = ResolveTimeFrame(query.FromUtc, query.ToUtc);

        var buckets = await _attemptRepository.GetScoreTrendAsync(
            query.UserId,
            query.SubjectId,
            query.TopicId,
            fromUtc,
            toUtc,
            query.Granularity,
            query.AttemptType,
            query.Outcome,
            ct);

        return new MetricTrendResponse<ScoreTrendDto>(query.Granularity, fromUtc, toUtc, buckets);
    }

    private static (DateTime FromUtc, DateTime ToUtc) ResolveTimeFrame(DateTime? from, DateTime? to)
    {
        var toUtc = to ?? DateTime.UtcNow.Date;
        var fromUtc = from ?? toUtc.AddDays(-30);
        return (fromUtc, toUtc);
    }
}
