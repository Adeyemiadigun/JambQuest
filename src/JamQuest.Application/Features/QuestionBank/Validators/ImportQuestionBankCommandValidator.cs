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
                .NotEmpty().WithMessage("Book title is required.")
                .MaximumLength(100).WithMessage("Book title must not exceed 100 characters.");

            RuleFor(x => x.BankDto)
                .Must(b => (b.Chapters is not null && b.Chapters.Count > 0) || b.BonusSection is not null)
                .WithMessage("The question bank must contain at least one chapter or a bonus section.");

            When(x => x.BankDto.Chapters is not null, () =>
            {
                RuleForEach(x => x.BankDto.Chapters).SetValidator(new QuestionBankChapterDtoValidator());
            });

            When(x => x.BankDto.BonusSection is not null, () =>
            {
                RuleFor(x => x.BankDto.BonusSection!).SetValidator(new QuestionBankChapterDtoValidator());
            });
        });
    }
}

internal sealed class QuestionBankChapterDtoValidator : AbstractValidator<QuestionBankChapterDto>
{
    public QuestionBankChapterDtoValidator()
    {
        RuleFor(c => c.Title)
            .NotEmpty().WithMessage("Chapter title is required.")
            .MaximumLength(200).WithMessage("Chapter title must not exceed 200 characters.");

        RuleFor(c => c.Questions)
            .NotNull().WithMessage("Chapter questions list is required.");

        RuleForEach(c => c.Questions).ChildRules(question =>
        {
            question.RuleFor(q => q.Question)
                .NotEmpty().WithMessage("Question text is required.")
                .MaximumLength(2000).WithMessage("Question text must not exceed 2000 characters.");

            question.RuleFor(q => q.Explanation)
                .MaximumLength(4000).WithMessage("Explanation must not exceed 4000 characters.");

            question.RuleFor(q => q.ExamReference)
                .MaximumLength(50).WithMessage("Exam reference must not exceed 50 characters.");

            question.RuleFor(q => q.DiagramDescription)
                .MaximumLength(500).WithMessage("Diagram description must not exceed 500 characters.");

            question.RuleFor(q => q.ImageUrl)
                .MaximumLength(500).WithMessage("Image URL must not exceed 500 characters.");

            question.RuleFor(q => q.Options)
                .NotNull().WithMessage("Question options are required.")
                .Must(o => o is not null && o.Count >= 2)
                .WithMessage("Each question must have at least two options.")
                .Must(o => o is null || o.Values.All(v => !string.IsNullOrWhiteSpace(v) && v.Length <= 500))
                .WithMessage("Each option text must be non-empty and 500 characters or fewer.");

            question.RuleFor(q => q.CorrectAnswer)
                .NotEmpty().WithMessage("Correct answer is required.");
        });
    }
}
