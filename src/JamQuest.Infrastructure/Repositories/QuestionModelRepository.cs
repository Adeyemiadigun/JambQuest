using JamQuest.Application.DTOs;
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
            .AsNoTracking()
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .AsSplitQuery()
            .ToListAsync(ct);

    public Task<List<QuestionModel>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default) =>
        Db.QuestionModels
            .AsNoTracking()
            .Where(qm => qm.SubjectId == subjectId)
            .OrderByDescending(qm => qm.TotalOccurrences)
            .ToListAsync(ct);

    public async Task<PagedResult<QuestionModelDto>> GetPagedBySubjectIdAsync(
        int subjectId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = Db.QuestionModels
            .AsNoTracking()
            .Where(qm => qm.SubjectId == subjectId);

        var totalCount = await query.CountAsync(ct);
        if (totalCount == 0)
            return PagedResult<QuestionModelDto>.Empty(page, pageSize);

        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        if (page > totalPages)
            return new PagedResult<QuestionModelDto>([], page, pageSize, totalCount, totalPages);

        var items = await query
            .OrderByDescending(qm => qm.TotalOccurrences)
            .ThenBy(qm => qm.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(qm => new QuestionModelDto(
                qm.Id,
                qm.ModelName,
                qm.Description,
                qm.TotalOccurrences,
                qm.FirstYearSeen,
                qm.LastYearSeen,
                qm.AvgYearsBetween,
                qm.DifficultyProfile))
            .ToListAsync(ct);

        return new PagedResult<QuestionModelDto>(items, page, pageSize, totalCount, totalPages);
    }

    public override Task<QuestionModel?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Db.QuestionModels
            .AsNoTracking()
            .Include(qm => qm.Instances)
            .ThenInclude(qmi => qmi.Question)
            .FirstOrDefaultAsync(qm => qm.Id == id, ct);

    public async Task DeleteBySubjectIdAsync(int subjectId, CancellationToken ct = default)
    {
        await Db.QuestionModelInstances
            .Where(qmi => qmi.Model.SubjectId == subjectId)
            .ExecuteDeleteAsync(ct);

        await Db.QuestionModels
            .Where(qm => qm.SubjectId == subjectId)
            .ExecuteDeleteAsync(ct);
    }
}
