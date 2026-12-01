using JamQuest.Application.Features.Attempts.Queries;

namespace JamQuest.Application.Features.Attempts.Validators;

public sealed class GetAttemptQuestionsQueryValidator : AbstractValidator<GetAttemptQuestionsQuery>
{
    public GetAttemptQuestionsQueryValidator()
    {
        RuleFor(x => x.AttemptId).GreaterThan(0);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
