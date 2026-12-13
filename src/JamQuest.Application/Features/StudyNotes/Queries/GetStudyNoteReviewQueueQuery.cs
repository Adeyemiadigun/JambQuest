namespace JamQuest.Application.Features.StudyNotes.Queries;

/// <summary>Admin review queue: needs_review notes and graded drafts, paged.</summary>
public record GetStudyNoteReviewQueueQuery(int Page = 1, int PageSize = 20) : IRequest<PagedResult<StudyNoteReviewItemDto>>;

public class GetStudyNoteReviewQueueQueryValidator : AbstractValidator<GetStudyNoteReviewQueueQuery>
{
    public GetStudyNoteReviewQueueQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 10_000).WithMessage("Page must be between 1 and 10000.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}

public class GetStudyNoteReviewQueueQueryHandler(IStudyNoteRepository studyNoteRepository)
    : IRequestHandler<GetStudyNoteReviewQueueQuery, PagedResult<StudyNoteReviewItemDto>>
{
    public async Task<PagedResult<StudyNoteReviewItemDto>> Handle(GetStudyNoteReviewQueueQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        return await studyNoteRepository.GetReviewQueueAsync(page, pageSize, ct);
    }
}
