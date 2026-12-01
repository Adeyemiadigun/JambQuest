using JamQuest.Application.Features.Attempts.Commands;

namespace JamQuest.Application.Features.Attempts.Validators;

public class SubmitAttemptAnswersCommandValidator : AbstractValidator<SubmitAttemptAnswersCommand>
{
    public SubmitAttemptAnswersCommandValidator()
    {
        RuleFor(x => x.AttemptId)
            .GreaterThan(0).WithMessage("Valid attempt is required.");

        RuleFor(x => x.Answers)
            .NotNull().WithMessage("Answers are required.")
            .NotEmpty().WithMessage("At least one answer must be submitted.")
            .Must(answers => answers is null || answers.Select(a => a.QuestionId).Distinct().Count() == answers.Count)
            .WithMessage("Each question may only be answered once per attempt.");

        RuleForEach(x => x.Answers).ChildRules(answer =>
        {
            answer.RuleFor(a => a.QuestionId)
                .GreaterThan(0).WithMessage("Valid question is required.");

            answer.RuleFor(a => a.SelectedOptionId)
                .GreaterThan(0)
                .When(a => a.SelectedOptionId.HasValue)
                .WithMessage("Valid selected option is required.");

            answer.RuleFor(a => a.TimeTakenSeconds)
                .InclusiveBetween(0, 3600)
                .WithMessage("Time taken must be between 0 and 3600 seconds.");
        });
    }
}
