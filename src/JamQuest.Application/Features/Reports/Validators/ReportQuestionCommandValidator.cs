using JamQuest.Application.Features.Reports.Commands;

namespace JamQuest.Application.Features.Reports.Validators;

public class ReportQuestionCommandValidator : AbstractValidator<ReportQuestionCommand>
{
    public ReportQuestionCommandValidator()
    {
        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("Valid question is required.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason is required.")
            .MaximumLength(100).WithMessage("Reason must not exceed 100 characters.")
            .Must(reason => !string.IsNullOrWhiteSpace(reason) && QuestionReportReasons.All.Contains(reason.Trim()))
            .WithMessage($"Reason must be one of: {string.Join(", ", QuestionReportReasons.All)}.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");
    }
}
