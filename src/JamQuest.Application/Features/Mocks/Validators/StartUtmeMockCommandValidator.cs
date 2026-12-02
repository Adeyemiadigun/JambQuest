using JamQuest.Application.Features.Mocks.Commands;

namespace JamQuest.Application.Features.Mocks.Validators;

public sealed class StartUtmeMockCommandValidator : AbstractValidator<StartUtmeMockCommand>
{
    public StartUtmeMockCommandValidator()
    {
        RuleFor(x => x.SubjectIds)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("Exactly four subjects are required.")
            .Must(ids => ids is not null && ids.Count == 4 && ids.Distinct().Count() == 4)
            .WithMessage("A UTME mock requires exactly four distinct subjects.");

        RuleFor(x => x.TargetCutoff)
            .InclusiveBetween(0, 400)
            .When(x => x.TargetCutoff.HasValue);

        RuleFor(x => x.TimeLimitMinutes).InclusiveBetween(60, 180);
    }
}
