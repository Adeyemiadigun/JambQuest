using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Attempts.Queries;

public record GetAttemptHistoryQuery(
    int UserId,
    int? SubjectId,
    int? TopicId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<AttemptHistoryItemDto>>;

public sealed class GetAttemptHistoryQueryHandler(
    IAttemptRepository attemptRepository,
    ISubjectRepository subjectRepository)
    : IRequestHandler<GetAttemptHistoryQuery, PagedResult<AttemptHistoryItemDto>>
{
    public async Task<PagedResult<AttemptHistoryItemDto>> Handle(GetAttemptHistoryQuery query, CancellationToken ct)
    {
        if (query.TopicId.HasValue)
        {
            if (!query.SubjectId.HasValue)
                throw new BusinessRuleViolationException("InvalidFilter", "SubjectId is required when TopicId is supplied.");

            if (!await subjectRepository.TopicBelongsToSubjectAsync(query.SubjectId.Value, query.TopicId.Value, ct))
                throw new BusinessRuleViolationException(
                    "InvalidTopic",
                    $"Topic {query.TopicId.Value} does not belong to subject {query.SubjectId.Value}.");
        }

        return await attemptRepository.GetHistoryAsync(
            query.UserId,
            query.SubjectId,
            query.TopicId,
            query.Page,
            query.PageSize,
            ct);
    }
}
