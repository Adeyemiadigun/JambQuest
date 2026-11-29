using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class QuestionRepository : IQuestionRepository
{
    private readonly AppDbContext _db;

    public QuestionRepository(AppDbContext db) => _db = db;

    public Task<List<Question>> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        _db.Questions
            .Include(q => q.Options)
            .Where(q => q.SubtopicId == subtopicId)
            .ToListAsync(ct);

    public Task<Question?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.Questions
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == id, ct);

    public Task<List<Question>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        _db.Questions
            .Include(q => q.Options)
            .Include(q => q.Subtopic)
            .ThenInclude(st => st.Topic)
            .ThenInclude(t => t.Subject)
            .Where(q => q.Subtopic.Topic.SubjectId == subjectId)
            .ToListAsync(ct);

    public Task<List<Question>> GetByTopicIdAsync(int topicId, CancellationToken ct = default) =>
        _db.Questions
            .Include(q => q.Options)
            .Where(q => q.Subtopic.TopicId == topicId)
            .ToListAsync(ct);

    public Task AddRangeAsync(IEnumerable<Question> questions, CancellationToken ct = default)
    {
        _db.Questions.AddRange(questions);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
