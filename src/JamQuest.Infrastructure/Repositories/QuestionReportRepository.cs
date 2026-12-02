using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class QuestionReportRepository : Repository<QuestionReport>, IQuestionReportRepository
{
    public QuestionReportRepository(AppDbContext db) : base(db) { }

    public async Task<(List<QuestionReport> Items, int TotalCount)> GetOpenReportsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var query = Db.QuestionReports
            .AsNoTracking()
            .Where(r => r.Status == "open");

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Include(r => r.Question)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }
}
