using JamQuest.Application.Features.TopicPrerequisites.Commands;

namespace JamQuest.Application.Features.TopicPrerequisites.Validators;

public sealed class CreateTopicPrerequisiteCommandValidator : AbstractValidator<CreateTopicPrerequisiteCommand>
{
    public CreateTopicPrerequisiteCommandValidator()
    {
        RuleFor(x => x.TopicId).GreaterThan(0);
        RuleFor(x => x.PrerequisiteTopicId).GreaterThan(0);
        RuleFor(x => x.PrerequisiteTopicId)
            .NotEqual(x => x.TopicId)
            .WithMessage("A topic cannot be its own prerequisite.");
        RuleFor(x => x.Strength).InclusiveBetween(1, 5);
    }
}
