using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class StudentTopicInsightRepository : Repository<StudentTopicInsight>, IStudentTopicInsightRepository
{
    public StudentTopicInsightRepository(AppDbContext db) : base(db) { }

    public Task<StudentTopicInsight?> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default) =>
        Db.StudentTopicInsights
            .Include(i => i.Subtopic)
            .FirstOrDefaultAsync(i => i.UserId == userId && i.SubtopicId == subtopicId, ct);

    public Task<List<StudentTopicInsight>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.StudentTopicInsights
            .Include(i => i.Subtopic)
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);
}
