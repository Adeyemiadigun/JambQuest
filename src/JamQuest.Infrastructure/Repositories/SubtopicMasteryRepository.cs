using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class SubtopicMasteryRepository : Repository<SubtopicMastery>, ISubtopicMasteryRepository
{
    public SubtopicMasteryRepository(AppDbContext db) : base(db) { }

    public Task<SubtopicMastery?> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default) =>
        Db.SubtopicMasteries
            .Include(m => m.Subtopic)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.SubtopicId == subtopicId, ct);

    public Task<List<SubtopicMastery>> GetByUserAndSubtopicsAsync(
        int userId,
        IReadOnlyCollection<int> subtopicIds,
        CancellationToken ct = default) =>
        Db.SubtopicMasteries
            .Include(m => m.Subtopic)
            .Where(m => m.UserId == userId && subtopicIds.Contains(m.SubtopicId))
            .ToListAsync(ct);

    public Task<List<SubtopicMastery>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.SubtopicMasteries
            .AsNoTracking()
            .Include(m => m.Subtopic)
            .Where(m => m.UserId == userId)
            .ToListAsync(ct);
}
