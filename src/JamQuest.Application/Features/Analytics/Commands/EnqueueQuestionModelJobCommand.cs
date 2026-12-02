using FluentValidation;
using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Analytics.Commands;

public record EnqueueQuestionModelJobCommand(int SubjectId, double SimilarityThreshold = 0.82)
    : IRequest<QuestionModelJobStatus>;

public sealed class EnqueueQuestionModelJobCommandValidator : AbstractValidator<EnqueueQuestionModelJobCommand>
{
    public EnqueueQuestionModelJobCommandValidator()
    {
        RuleFor(x => x.SubjectId)
            .GreaterThan(0)
            .WithMessage("Valid subject is required.");

        RuleFor(x => x.SimilarityThreshold)
            .GreaterThan(0)
            .LessThanOrEqualTo(1)
            .WithMessage("Similarity threshold must be between 0 (exclusive) and 1 (inclusive).");
    }
}

public sealed class EnqueueQuestionModelJobCommandHandler(IQuestionModelJobQueue jobQueue)
    : IRequestHandler<EnqueueQuestionModelJobCommand, QuestionModelJobStatus>
{
    public Task<QuestionModelJobStatus> Handle(EnqueueQuestionModelJobCommand command, CancellationToken ct) =>
        jobQueue.EnqueueAsync(command.SubjectId, command.SimilarityThreshold, ct);
}
