using JamQuest.Application.Features.Attempts.Commands;

namespace JamQuest.Application.Features.Attempts.Validators;

public class StartAttemptCommandValidator : AbstractValidator<StartAttemptCommand>
{
    public StartAttemptCommandValidator()
    {
        RuleFor(x => x.SubjectId)
            .GreaterThan(0).WithMessage("Valid subject is required.");

        RuleFor(x => x.SubtopicId)
            .GreaterThan(0)
            .When(x => x.SubtopicId.HasValue)
            .WithMessage("Valid subtopic is required.");

        RuleFor(x => x.TimeLimitMinutes)
            .InclusiveBetween(1, 240)
            .WithMessage("Time limit must be between 1 and 240 minutes.");

        RuleFor(x => x.QuestionCount)
            .InclusiveBetween(1, 200)
            .When(x => x.QuestionCount.HasValue)
            .WithMessage("Question count must be between 1 and 200.");
    }
}
