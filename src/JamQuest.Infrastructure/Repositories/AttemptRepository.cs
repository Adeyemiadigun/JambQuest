using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class AttemptRepository : Repository<Attempt>, IAttemptRepository
{
    public AttemptRepository(AppDbContext db) : base(db) { }

    public override Task<Attempt?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Db.Attempts
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Options)
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Subtopic)
            .Include(a => a.Subtopic)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Attempt?> GetByIdReadOnlyAsync(int id, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Options)
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Subtopic)
            .Include(a => a.Subtopic)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<List<Attempt>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);

    public async Task<(int TotalAttempts, double AverageScore)> GetUserDashboardStatsAsync(
        int userId,
        CancellationToken ct = default)
    {
        var summary = await Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue && a.TotalQuestions > 0)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalAttempts = g.Count(),
                AverageScore = g.Average(a => (double)a.Score / a.TotalQuestions * 100.0)
            })
            .FirstOrDefaultAsync(ct);

        return summary is null
            ? (0, 0)
            : (summary.TotalAttempts, Math.Round(summary.AverageScore, 1));
    }

    public Task<List<Attempt>> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.SubtopicId == subtopicId && a.CompletedAt.HasValue)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);
}
