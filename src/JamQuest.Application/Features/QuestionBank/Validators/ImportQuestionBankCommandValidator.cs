using JamQuest.Application.Features.QuestionBank.Commands;

namespace JamQuest.Application.Features.QuestionBank.Validators;

public class ImportQuestionBankCommandValidator : AbstractValidator<ImportQuestionBankCommand>
{
    public ImportQuestionBankCommandValidator()
    {
        RuleFor(x => x.BankDto)
            .NotNull().WithMessage("Question bank payload is required.");

        When(x => x.BankDto is not null, () =>
        {
            RuleFor(x => x.BankDto.Book)
                .NotEmpty().WithMessage("Book title is required.");

            RuleFor(x => x.BankDto.Chapters)
                .NotNull().WithMessage("Chapters are required.")
                .NotEmpty().WithMessage("The question bank must contain at least one chapter.");

            RuleForEach(x => x.BankDto.Chapters).ChildRules(chapter =>
            {
                chapter.RuleFor(c => c.Title)
                    .NotEmpty().WithMessage("Chapter title is required.");

                chapter.RuleFor(c => c.Questions)
                    .NotNull().WithMessage("Chapter questions list is required.");

                chapter.RuleForEach(c => c.Questions).ChildRules(question =>
                {
                    question.RuleFor(q => q.Question)
                        .NotEmpty().WithMessage("Question text is required.");

                    question.RuleFor(q => q.Options)
                        .NotNull().WithMessage("Question options are required.")
                        .Must(o => o is not null && o.Count >= 2)
                        .WithMessage("Each question must have at least two options.");

                    question.RuleFor(q => q.CorrectAnswer)
                        .NotEmpty().WithMessage("Correct answer is required.");
                });
            });
        });
    }
}
