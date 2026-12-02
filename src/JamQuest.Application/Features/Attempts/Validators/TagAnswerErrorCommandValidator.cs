using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Domain.Entities;

namespace JamQuest.Application.Features.Attempts.Validators;

public sealed class TagAnswerErrorCommandValidator : AbstractValidator<TagAnswerErrorCommand>
{
    public TagAnswerErrorCommandValidator()
    {
        RuleFor(x => x.AttemptId).GreaterThan(0);
        RuleFor(x => x.QuestionId).GreaterThan(0);
        RuleFor(x => x.Category)
            .Must(AnswerErrorCategory.IsValid)
            .WithMessage(
                "InvalidErrorCategory: use forgot_formula, unit_conversion_arithmetic, misread_question, or did_not_understand_concept.");
    }
}
