using JamQuest.Application.Features.Attempts.Commands;

namespace JamQuest.Application.Features.Attempts.Validators;

public class SubmitAttemptAnswersCommandValidator : AbstractValidator<SubmitAttemptAnswersCommand>
{
    public SubmitAttemptAnswersCommandValidator()
    {
        RuleFor(x => x.AttemptId).GreaterThan(0).WithMessage("Valid attempt is required.");
        RuleForEach(x => x.Answers).ChildRules(answers =>
        {
            answers.RuleFor(a => a.QuestionId).GreaterThan(0).WithMessage("Valid question is required.");
        });
    }
}
