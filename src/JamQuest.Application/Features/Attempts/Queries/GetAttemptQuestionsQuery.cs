using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Attempts.Queries;

public record GetAttemptQuestionsQuery(int UserId, int AttemptId, int Page = 1, int PageSize = 50) : IRequest<PagedResult<QuestionDto>>;

public sealed class GetAttemptQuestionsQueryHandler(IAttemptRepository attemptRepository)
    : IRequestHandler<GetAttemptQuestionsQuery, PagedResult<QuestionDto>>
{
    public async Task<PagedResult<QuestionDto>> Handle(GetAttemptQuestionsQuery query, CancellationToken ct)
    {
        var attempt = await attemptRepository.GetByIdReadOnlyAsync(query.AttemptId, ct)
            ?? throw new EntityNotFoundException("Attempt", query.AttemptId);
        if (attempt.UserId != query.UserId)
            throw new ForbiddenException("You do not own this attempt.");

        return await attemptRepository.GetAssignedQuestionsAsync(query.AttemptId, query.Page, query.PageSize, ct);
    }
}
