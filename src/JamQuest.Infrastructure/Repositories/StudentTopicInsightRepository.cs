using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class StudentTopicInsightRepository : IStudentTopicInsightRepository
{
    private readonly AppDbContext _db;

    public StudentTopicInsightRepository(AppDbContext db) => _db = db;

    public Task<StudentTopicInsight?> GetByUserAndSubtopicAsync(int userId, int subtopicId, CancellationToken ct = default) =>
        _db.StudentTopicInsights
            .Include(i => i.Subtopic)
            .FirstOrDefaultAsync(i => i.UserId == userId && i.SubtopicId == subtopicId, ct);

    public Task<List<StudentTopicInsight>> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        _db.StudentTopicInsights
            .Include(i => i.Subtopic)
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);

    public Task AddAsync(StudentTopicInsight insight, CancellationToken ct = default)
    {
        _db.StudentTopicInsights.Add(insight);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
