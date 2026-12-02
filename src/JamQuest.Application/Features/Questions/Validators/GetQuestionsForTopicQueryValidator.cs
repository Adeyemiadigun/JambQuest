using JamQuest.Application.Features.Questions.Queries;

namespace JamQuest.Application.Features.Questions.Validators;

public class GetQuestionsForTopicQueryValidator : AbstractValidator<GetQuestionsForTopicQuery>
{
    public GetQuestionsForTopicQueryValidator()
    {
        RuleFor(x => x.TopicId).GreaterThan(0).WithMessage("Valid topic is required.");
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000).WithMessage("Page must be between 1 and 10000.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}
