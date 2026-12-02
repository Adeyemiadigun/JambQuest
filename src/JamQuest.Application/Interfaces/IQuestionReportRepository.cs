namespace JamQuest.Application.Interfaces;

public interface IQuestionReportRepository
{
    Task<QuestionReport?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<(List<QuestionReport> Items, int TotalCount)> GetOpenReportsAsync(int page, int pageSize, CancellationToken ct = default);
    Task AddAsync(QuestionReport report, CancellationToken ct = default);
}
