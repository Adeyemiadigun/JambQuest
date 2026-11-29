namespace JamQuest.Application.Interfaces;

public interface IQuestionReportRepository
{
    Task AddAsync(QuestionReport report, CancellationToken ct = default);
    Task<List<QuestionReport>> GetOpenReportsAsync(CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
