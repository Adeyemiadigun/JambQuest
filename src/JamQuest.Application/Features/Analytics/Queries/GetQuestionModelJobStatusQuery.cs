using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Analytics.Queries;

public record GetQuestionModelJobStatusQuery(Guid JobId) : IRequest<QuestionModelJobStatus>;

public sealed class GetQuestionModelJobStatusQueryHandler(IQuestionModelJobQueue jobQueue)
    : IRequestHandler<GetQuestionModelJobStatusQuery, QuestionModelJobStatus>
{
    public async Task<QuestionModelJobStatus> Handle(GetQuestionModelJobStatusQuery query, CancellationToken ct) =>
        await jobQueue.GetStatusAsync(query.JobId, ct)
            ?? throw new EntityNotFoundException("QuestionModelJob", query.JobId);
}
