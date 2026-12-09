using JamQuest.Application.Features.Analytics.Queries;

namespace JamQuest.Application.Features.Analytics.Validators;

public sealed class GetMasteryByTopicQueryValidator : AbstractValidator<GetMasteryByTopicQuery>
{
    public GetMasteryByTopicQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).When(x => x.SubjectId.HasValue);
        RuleFor(x => x.FromUtc)
            .LessThanOrEqualTo(x => x.ToUtc)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue)
            .WithMessage("FromUtc must be on or before ToUtc.");
    }
}
