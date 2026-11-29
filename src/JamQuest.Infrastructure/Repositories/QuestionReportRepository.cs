using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class QuestionReportRepository : IQuestionReportRepository
{
    private readonly AppDbContext _db;

    public QuestionReportRepository(AppDbContext db) => _db = db;

    public Task AddAsync(QuestionReport report, CancellationToken ct = default)
    {
        _db.QuestionReports.Add(report);
        return Task.CompletedTask;
    }

    public Task<List<QuestionReport>> GetOpenReportsAsync(CancellationToken ct = default) =>
        _db.QuestionReports
            .Where(r => r.Status == "open")
            .ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
