using JamQuest.Application.Features.Attempts.Queries;

namespace JamQuest.Application.Features.Attempts.Validators;

public sealed class GetDashboardQueryValidator : AbstractValidator<GetDashboardQuery>
{
    public GetDashboardQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).When(x => x.SubjectId.HasValue);
        RuleFor(x => x.TopicId).GreaterThan(0).When(x => x.TopicId.HasValue);
        RuleFor(x => x.SubjectId)
            .GreaterThan(0)
            .When(x => x.TopicId.HasValue)
            .WithMessage("SubjectId is required when TopicId is supplied.");
    }
}
