namespace JamQuest.Application.Features.Analytics.Queries;

public record GetStudyTimeQuery(
    int UserId,
    int? SubjectId = null,
    int? TopicId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string Granularity = "day",
    string AttemptType = "practice") : IRequest<MetricTrendResponse<StudyTimeDto>>;

public class GetStudyTimeQueryHandler : IRequestHandler<GetStudyTimeQuery, MetricTrendResponse<StudyTimeDto>>
{
    private readonly IAttemptRepository _attemptRepository;
    private readonly ISubjectRepository _subjectRepository;

    public GetStudyTimeQueryHandler(IAttemptRepository attemptRepository, ISubjectRepository subjectRepository)
    {
        _attemptRepository = attemptRepository;
        _subjectRepository = subjectRepository;
    }

    public async Task<MetricTrendResponse<StudyTimeDto>> Handle(GetStudyTimeQuery query, CancellationToken ct)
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

        var (fromUtc, toUtc) = ResolveTimeFrame(query.FromUtc, query.ToUtc);

        var buckets = await _attemptRepository.GetStudyTimeAsync(
            query.UserId,
            query.SubjectId,
            query.TopicId,
            fromUtc,
            toUtc,
            query.Granularity,
            query.AttemptType,
            ct);

        return new MetricTrendResponse<StudyTimeDto>(query.Granularity, fromUtc, toUtc, buckets);
    }

    private static (DateTime FromUtc, DateTime ToUtc) ResolveTimeFrame(DateTime? from, DateTime? to)
    {
        var toUtc = to ?? DateTime.UtcNow.Date;
        var fromUtc = from ?? toUtc.AddDays(-30);
        return (fromUtc, toUtc);
    }
}
