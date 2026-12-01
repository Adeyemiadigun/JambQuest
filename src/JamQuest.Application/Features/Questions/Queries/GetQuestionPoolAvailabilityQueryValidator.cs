namespace JamQuest.Application.Features.Questions.Queries;

public sealed class GetQuestionPoolAvailabilityQueryValidator : AbstractValidator<GetQuestionPoolAvailabilityQuery>
{
    public GetQuestionPoolAvailabilityQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0);
        RuleFor(x => x.TopicId).GreaterThan(0).When(x => x.TopicId.HasValue);
    }
}
