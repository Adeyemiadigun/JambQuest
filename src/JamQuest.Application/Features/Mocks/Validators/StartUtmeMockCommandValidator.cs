using JamQuest.Application.Features.Mocks.Commands;

namespace JamQuest.Application.Features.Mocks.Validators;

public sealed class StartUtmeMockCommandValidator : AbstractValidator<StartUtmeMockCommand>
{
    public StartUtmeMockCommandValidator()
    {
        RuleFor(x => x.SubjectIds)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("At least one subject is required.")
            .Must(ids => ids is not null && ids.Count >= 1 && ids.Count <= StartUtmeMockCommandHandler.MaxMockSubjects)
            .WithMessage($"A UTME mock needs between 1 and {StartUtmeMockCommandHandler.MaxMockSubjects} subjects.")
            .Must(ids => ids is not null && ids.Distinct().Count() == ids.Count)
            .WithMessage("A UTME mock cannot contain the same subject twice.");

        RuleFor(x => x.TargetCutoff)
            .InclusiveBetween(0, 400)
            .When(x => x.TargetCutoff.HasValue);

        // The clock is derived from the assembled question count. The handler
        // enforces the upper bound once it knows how many questions were selected.
        RuleFor(x => x.TimeLimitMinutes)
            .GreaterThanOrEqualTo(Domain.Services.UtmeMockScoring.MinimumMockTimeLimitMinutes)
            .When(x => x.TimeLimitMinutes.HasValue);
    }
}
