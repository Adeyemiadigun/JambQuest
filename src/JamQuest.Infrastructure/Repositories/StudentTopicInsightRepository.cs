using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class StudentTopicInsightRepository : Repository<StudentTopicInsight>, IStudentTopicInsightRepository
{
    public StudentTopicInsightRepository(AppDbContext db) : base(db) { }

    public Task<StudentTopicInsight?> GetByUserAndTopicAsync(int userId, int topicId, CancellationToken ct = default) =>
        Db.StudentTopicInsights
            .Include(i => i.Topic)
            .FirstOrDefaultAsync(i => i.UserId == userId && i.TopicId == topicId, ct);

    public Task<List<StudentTopicInsight>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.StudentTopicInsights
            .Include(i => i.Topic)
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);
}