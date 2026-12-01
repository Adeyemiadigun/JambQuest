using JamQuest.Application.Features.Mistakes.Queries;

namespace JamQuest.Application.Features.Mistakes.Validators;

public sealed class GetMistakesQueryValidator : AbstractValidator<GetMistakesQuery>
{
    public GetMistakesQueryValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => status is "active" or "resolved" or "all")
            .WithMessage("Status must be active, resolved, or all.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
