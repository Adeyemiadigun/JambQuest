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

public record GetOpenQuestionReportsQuery : IRequest<List<QuestionReportDto>>;

public class GetOpenQuestionReportsQueryHandler(IQuestionReportRepository reportRepository)
    : IRequestHandler<GetOpenQuestionReportsQuery, List<QuestionReportDto>>
{
    public async Task<List<QuestionReportDto>> Handle(GetOpenQuestionReportsQuery query, CancellationToken ct)
    {
        var reports = await reportRepository.GetOpenReportsAsync(ct);
        return reports.Select(r => new QuestionReportDto(
            r.Id,
            r.QuestionId,
            r.Question?.QuestionText ?? string.Empty,
            r.UserId,
            r.Reason,
            r.Description,
            r.Status,
            r.CreatedAt)).ToList();
    }
}
