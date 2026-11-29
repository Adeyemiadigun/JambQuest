using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class QuestionReportRepository : Repository<QuestionReport>, IQuestionReportRepository
{
    public QuestionReportRepository(AppDbContext db) : base(db) { }

    public Task<List<QuestionReport>> GetOpenReportsAsync(CancellationToken ct = default) =>
        Db.QuestionReports
            .AsNoTracking()
            .Include(r => r.Question)
            .Where(r => r.Status == "open")
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);
}
