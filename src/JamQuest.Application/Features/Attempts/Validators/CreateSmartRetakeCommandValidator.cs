using JamQuest.Application.Features.Attempts.Commands;

namespace JamQuest.Application.Features.Attempts.Validators;

public sealed class CreateSmartRetakeCommandValidator : AbstractValidator<CreateSmartRetakeCommand>
{
    public CreateSmartRetakeCommandValidator()
    {
        RuleFor(x => x.SourceAttemptId).GreaterThan(0);
        RuleFor(x => x.SubjectId).GreaterThan(0);
        RuleFor(x => x.TopicId).GreaterThan(0).When(x => x.TopicId.HasValue);
        RuleFor(x => x.QuestionCount).InclusiveBetween(5, 40);
        RuleFor(x => x.TimeLimitMinutes).InclusiveBetween(1, 240);
    }
}
