using JamQuest.Application.Features.Analytics.Queries;

namespace JamQuest.Application.Features.Analytics.Validators;

public sealed class GetScoreTrendQueryValidator : AbstractValidator<GetScoreTrendQuery>
{
    public GetScoreTrendQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).When(x => x.SubjectId.HasValue);
        RuleFor(x => x.TopicId).GreaterThan(0).When(x => x.TopicId.HasValue);
        RuleFor(x => x.SubjectId)
            .NotNull()
            .WithMessage("SubjectId is required when TopicId is supplied.")
            .When(x => x.TopicId.HasValue);
        RuleFor(x => x.FromUtc)
            .LessThanOrEqualTo(x => x.ToUtc)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue)
            .WithMessage("FromUtc must be on or before ToUtc.");
        RuleFor(x => x.Granularity)
            .Must(g => g is "day" or "week" or "month")
            .WithMessage("Granularity must be day, week, or month.");
        RuleFor(x => x.AttemptType)
            .Must(t => t is "practice" or "mock" or "all")
            .WithMessage("AttemptType must be practice, mock, or all.");
        RuleFor(x => x.Outcome)
            .Must(o => o is "passed" or "failed" or "all")
            .WithMessage("Outcome must be passed, failed, or all.");
    }
}
