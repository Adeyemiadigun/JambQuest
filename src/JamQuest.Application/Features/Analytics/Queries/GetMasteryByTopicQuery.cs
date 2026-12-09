namespace JamQuest.Application.Features.Analytics.Queries;

public record GetMasteryByTopicQuery(
    int UserId,
    int? SubjectId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null) : IRequest<MasteryByTopicResponse>;

public class GetMasteryByTopicQueryHandler : IRequestHandler<GetMasteryByTopicQuery, MasteryByTopicResponse>
{
    private readonly IAttemptRepository _attemptRepository;
    private readonly ISubjectRepository _subjectRepository;

    public GetMasteryByTopicQueryHandler(IAttemptRepository attemptRepository, ISubjectRepository subjectRepository)
    {
        _attemptRepository = attemptRepository;
        _subjectRepository = subjectRepository;
    }

    public async Task<MasteryByTopicResponse> Handle(GetMasteryByTopicQuery query, CancellationToken ct)
    {
        if (query.SubjectId.HasValue)
        {
            var subject = await _subjectRepository.GetByIdAsync(query.SubjectId.Value, ct);
            if (subject is null) throw new EntityNotFoundException("Subject", query.SubjectId.Value);
        }

        var (fromUtc, toUtc) = ResolveTimeFrame(query.FromUtc, query.ToUtc);

        var topics = await _attemptRepository.GetMasteryByTopicAsync(
            query.UserId,
            query.SubjectId,
            fromUtc,
            toUtc,
            ct);

        return new MasteryByTopicResponse(topics);
    }

    private static (DateTime FromUtc, DateTime ToUtc) ResolveTimeFrame(DateTime? from, DateTime? to)
    {
        var toUtc = to ?? DateTime.UtcNow.Date;
        var fromUtc = from ?? toUtc.AddDays(-30);
        return (fromUtc, toUtc);
    }
}
