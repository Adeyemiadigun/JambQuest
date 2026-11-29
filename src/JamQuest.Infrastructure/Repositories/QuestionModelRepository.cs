using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class QuestionModelRepository : IQuestionModelRepository
{
    private readonly AppDbContext _db;

    public QuestionModelRepository(AppDbContext db) => _db = db;

    public Task<List<QuestionModel>> GetAllAsync(CancellationToken ct = default) =>
        _db.QuestionModels
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .ToListAsync(ct);

    public Task<List<QuestionModel>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        _db.QuestionModels
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .Where(qm => qm.Instances.Any(qmi => qmi.Question.Subtopic.Topic.SubjectId == subjectId))
            .ToListAsync(ct);

    public Task<QuestionModel?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.QuestionModels
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .FirstOrDefaultAsync(qm => qm.Id == id, ct);

    public Task AddRangeAsync(IEnumerable<QuestionModel> models, CancellationToken ct = default)
    {
        _db.QuestionModels.AddRange(models);
        return Task.CompletedTask;
    }

    public async Task DeleteAllAsync(CancellationToken ct = default)
    {
        await _db.QuestionModelInstances.ExecuteDeleteAsync(ct);
        await _db.QuestionModels.ExecuteDeleteAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
