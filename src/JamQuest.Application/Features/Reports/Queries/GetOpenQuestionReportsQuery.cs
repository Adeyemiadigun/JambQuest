namespace JamQuest.Application.Features.Reports.Queries;

public record QuestionReportDto(
    int Id,
    int QuestionId,
    string QuestionText,
    int? UserId,
    string Reason,
    string? Description,
    string Status,
    DateTime CreatedAt);

public record GetOpenQuestionReportsQuery(int Page = 1, int PageSize = 20) : IRequest<PagedResult<QuestionReportDto>>;

public class GetOpenQuestionReportsQueryHandler(IQuestionReportRepository reportRepository)
    : IRequestHandler<GetOpenQuestionReportsQuery, PagedResult<QuestionReportDto>>
{
    public async Task<PagedResult<QuestionReportDto>> Handle(GetOpenQuestionReportsQuery query, CancellationToken ct)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var (reports, totalCount) = await reportRepository.GetOpenReportsAsync(page, pageSize, ct);
        var items = reports.Select(r => new QuestionReportDto(
            r.Id,
            r.QuestionId,
            r.Question?.QuestionText ?? string.Empty,
            r.UserId,
            r.Reason,
            r.Description,
            r.Status,
            r.CreatedAt)).ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<QuestionReportDto>(items, page, pageSize, totalCount, totalPages);
    }
}
