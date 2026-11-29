using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class AttemptRepository : IAttemptRepository
{
    private readonly AppDbContext _db;

    public AttemptRepository(AppDbContext db) => _db = db;

    public Task<Attempt?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.Attempts
            .Include(a => a.Answers)
            .ThenInclude(aa => aa.Question)
            .ThenInclude(q => q.Options)
            .Include(a => a.Subtopic)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<List<Attempt>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        _db.Attempts
            .Include(a => a.Answers)
            .Where(a => a.UserId == userId && a.CompletedAt.HasValue)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);

    public Task<List<Attempt>> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default) =>
        _db.Attempts
            .Where(a => a.UserId == userId && a.SubtopicId == subtopicId && a.CompletedAt.HasValue)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync(ct);

    public Task AddAsync(Attempt attempt, CancellationToken ct = default)
    {
        _db.Attempts.Add(attempt);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
