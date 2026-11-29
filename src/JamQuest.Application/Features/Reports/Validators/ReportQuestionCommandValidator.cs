using JamQuest.Application.Features.Reports.Commands;

namespace JamQuest.Application.Features.Reports.Validators;

public class ReportQuestionCommandValidator : AbstractValidator<ReportQuestionCommand>
{
    public ReportQuestionCommandValidator()
    {
        RuleFor(x => x.QuestionId).GreaterThan(0).WithMessage("Valid question is required.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Reason is required.");
    }
}
