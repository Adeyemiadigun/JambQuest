using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Questions.Queries;

public record GetQuestionPoolAvailabilityQuery(int UserId, int SubjectId, int? TopicId) : IRequest<QuestionPoolAvailabilityDto>;

public sealed class GetQuestionPoolAvailabilityQueryHandler(
    IQuestionRepository questionRepository,
    ISubjectRepository subjectRepository)
    : IRequestHandler<GetQuestionPoolAvailabilityQuery, QuestionPoolAvailabilityDto>
{
    public async Task<QuestionPoolAvailabilityDto> Handle(GetQuestionPoolAvailabilityQuery query, CancellationToken ct)
    {
        if (query.TopicId.HasValue &&
            !await subjectRepository.TopicBelongsToSubjectAsync(query.SubjectId, query.TopicId.Value, ct))
        {
            throw new BusinessRuleViolationException(
                "InvalidTopic",
                $"Topic {query.TopicId.Value} does not belong to subject {query.SubjectId}.");
        }

        return await questionRepository.GetPoolAvailabilityAsync(query.UserId, query.SubjectId, query.TopicId, ct);
    }
}
