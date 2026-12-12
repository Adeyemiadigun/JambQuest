namespace JamQuest.Application.Features.StudyNotes.Queries;

/// <summary>Recent AI study-note generation jobs, optionally filtered by topic and/or status, paged.</summary>
public record GetStudyNoteJobsQuery(int? TopicId = null, string? Status = null, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<StudyNoteJobDto>>;

public class GetStudyNoteJobsQueryValidator : AbstractValidator<GetStudyNoteJobsQuery>
{
    public GetStudyNoteJobsQueryValidator()
    {
        RuleFor(x => x.TopicId)
            .Must(topicId => topicId is null or > 0)
            .WithMessage("Valid topic is required.");
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000).WithMessage("Page must be between 1 and 10000.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}

public class GetStudyNoteJobsQueryHandler(IStudyNoteGenerationJobRepository generationJobRepository)
    : IRequestHandler<GetStudyNoteJobsQuery, PagedResult<StudyNoteJobDto>>
{
    public async Task<PagedResult<StudyNoteJobDto>> Handle(GetStudyNoteJobsQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        // Status passes through unchanged: GetRecentAsync matches it
        // case-insensitively, so no exact-match normalisation belongs here.
        var jobs = await generationJobRepository.GetRecentAsync(query.TopicId, query.Status, page, pageSize, ct);

        var items = jobs.Items.Select(job => new StudyNoteJobDto(
            job.Id,
            job.Kind,
            job.TopicId,
            job.StudentStudyNoteId,
            job.RequestedByUserId,
            job.Status,
            job.AttemptCount,
            job.FinalScore,
            job.Error,
            job.EnqueuedAtUtc,
            job.StartedAtUtc,
            job.CompletedAtUtc)).ToList();

        return new PagedResult<StudyNoteJobDto>(items, jobs.Page, jobs.PageSize, jobs.TotalCount, jobs.TotalPages);
    }
}
