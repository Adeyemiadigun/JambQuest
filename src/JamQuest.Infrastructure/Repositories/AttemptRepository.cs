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

    public Task<List<Attempt>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);

    public Task<List<Attempt>> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default) =>
        Db.Attempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.SubtopicId == subtopicId && a.CompletedAt.HasValue)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);
}
