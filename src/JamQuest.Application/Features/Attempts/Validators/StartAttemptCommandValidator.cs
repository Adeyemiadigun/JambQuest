using JamQuest.Application.Features.Attempts.Commands;

namespace JamQuest.Application.Features.Attempts.Validators;

public class StartAttemptCommandValidator : AbstractValidator<StartAttemptCommand>
{
    public StartAttemptCommandValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).WithMessage("Valid subject is required.");
        RuleFor(x => x.TimeLimitMinutes).GreaterThan(0).WithMessage("Time limit must be greater than zero.");
    }
}
