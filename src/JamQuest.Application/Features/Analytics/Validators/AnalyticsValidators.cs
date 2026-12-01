using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Features.Analytics.Queries;
using JamQuest.Application.Features.Questions.Queries;

namespace JamQuest.Application.Features.Analytics.Validators;

public class ComputeTopicTrendsCommandValidator : AbstractValidator<ComputeTopicTrendsCommand>
{
    public ComputeTopicTrendsCommandValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).WithMessage("Valid subject is required.");
    }
}

public class ComputeQuestionModelsCommandValidator : AbstractValidator<ComputeQuestionModelsCommand>
{
    public ComputeQuestionModelsCommandValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).WithMessage("Valid subject is required.");
        RuleFor(x => x.SimilarityThreshold)
            .GreaterThan(0).LessThanOrEqualTo(1)
            .WithMessage("Similarity threshold must be between 0 (exclusive) and 1 (inclusive).");
    }
}

public class GetTopicTrendQueryValidator : AbstractValidator<GetTopicTrendQuery>
{
    public GetTopicTrendQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).WithMessage("Valid subject is required.");
    }
}

public class GetHotTopicsQueryValidator : AbstractValidator<GetHotTopicsQuery>
{
    public GetHotTopicsQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).WithMessage("Valid subject is required.");
        RuleFor(x => x.Limit).InclusiveBetween(1, 50).WithMessage("Limit must be between 1 and 50.");
    }
}

public class GetOverdueTopicsQueryValidator : AbstractValidator<GetOverdueTopicsQuery>
{
    public GetOverdueTopicsQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).WithMessage("Valid subject is required.");
        RuleFor(x => x.Limit).InclusiveBetween(1, 50).WithMessage("Limit must be between 1 and 50.");
    }
}

public class GetQuestionModelsQueryValidator : AbstractValidator<GetQuestionModelsQuery>
{
    public GetQuestionModelsQueryValidator()
    {
        RuleFor(x => x.SubjectId).GreaterThan(0).WithMessage("Valid subject is required.");
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000).WithMessage("Page must be between 1 and 10000.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}

public class GetQuestionsForSubtopicQueryValidator : AbstractValidator<GetQuestionsForSubtopicQuery>
{
    public GetQuestionsForSubtopicQueryValidator()
    {
        RuleFor(x => x.SubtopicId).GreaterThan(0).WithMessage("Valid subtopic is required.");
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000).WithMessage("Page must be between 1 and 10000.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}
