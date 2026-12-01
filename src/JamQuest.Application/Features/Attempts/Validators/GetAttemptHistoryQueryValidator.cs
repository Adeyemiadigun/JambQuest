using JamQuest.Application.Features.Attempts.Queries;

namespace JamQuest.Application.Features.Attempts.Validators;

public sealed class GetAttemptHistoryQueryValidator : AbstractValidator<GetAttemptHistoryQuery>
{
    public GetAttemptHistoryQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.SubjectId).GreaterThan(0).When(x => x.TopicId.HasValue).WithMessage("SubjectId is required when TopicId is supplied.");
        RuleFor(x => x.TopicId).GreaterThan(0).When(x => x.TopicId.HasValue);
    }
}
