using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class SubtopicMasteryRepository : ISubtopicMasteryRepository
{
    private readonly AppDbContext _db;

    public SubtopicMasteryRepository(AppDbContext db) => _db = db;

    public Task<SubtopicMastery?> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default) =>
        _db.SubtopicMasteries
            .Include(m => m.Subtopic)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.SubtopicId == subtopicId, ct);

    public Task<List<SubtopicMastery>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        _db.SubtopicMasteries
            .Include(m => m.Subtopic)
            .Where(m => m.UserId == userId)
            .ToListAsync(ct);

    public Task AddAsync(SubtopicMastery mastery, CancellationToken ct = default)
    {
        _db.SubtopicMasteries.Add(mastery);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
