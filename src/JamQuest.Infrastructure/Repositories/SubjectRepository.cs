using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class SubjectRepository : Repository<Subject>, ISubjectRepository
{
    public SubjectRepository(AppDbContext db) : base(db) { }

    public Task<List<Subject>> GetAllActiveAsync(CancellationToken ct = default) =>
        Db.Subjects
            .Where(s => s.IsActive)
            .OrderBy(s => s.OrderIndex)
            .Include(s => s.Topics)
            .ThenInclude(t => t.Subtopics)
            .ThenInclude(st => st.Questions)
            .ToListAsync(ct);

    public Task<Subject?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        Db.Subjects
            .Include(s => s.Topics)
            .ThenInclude(t => t.Subtopics)
            .FirstOrDefaultAsync(s => s.Code == code, ct);
}
