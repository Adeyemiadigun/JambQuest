using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class QuestionModelRepository : Repository<QuestionModel>, IQuestionModelRepository
{
    public QuestionModelRepository(AppDbContext db) : base(db) { }

    public Task<List<QuestionModel>> GetAllAsync(CancellationToken ct = default) =>
        Db.QuestionModels
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .ToListAsync(ct);

    public Task<List<QuestionModel>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.QuestionModels
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .Where(qm => qm.Instances.Any(qmi => qmi.Question.Subtopic.Topic.SubjectId == subjectId))
            .ToListAsync(ct);

    public override Task<QuestionModel?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Db.QuestionModels
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .FirstOrDefaultAsync(qm => qm.Id == id, ct);

    public async Task DeleteAllAsync(CancellationToken ct = default)
    {
        await Db.QuestionModelInstances.ExecuteDeleteAsync(ct);
        await Db.QuestionModels.ExecuteDeleteAsync(ct);
    }
}
