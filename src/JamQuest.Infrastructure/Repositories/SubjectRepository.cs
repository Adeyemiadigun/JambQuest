using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class SubjectRepository : ISubjectRepository
{
    private readonly AppDbContext _db;

    public SubjectRepository(AppDbContext db) => _db = db;

    public Task<List<Subject>> GetAllActiveAsync(CancellationToken ct = default) =>
        _db.Subjects
            .Where(s => s.IsActive)
            .OrderBy(s => s.OrderIndex)
            .Include(s => s.Topics)
            .ThenInclude(t => t.Subtopics)
            .ThenInclude(st => st.Questions)
            .ToListAsync(ct);

    public Task<Subject?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.Subjects.FindAsync(new object[] { id }, ct).AsTask();

    public Task<Subject?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        _db.Subjects
            .Include(s => s.Topics)
            .ThenInclude(t => t.Subtopics)
            .FirstOrDefaultAsync(s => s.Code == code, ct);

    public Task AddAsync(Subject subject, CancellationToken ct = default)
    {
        _db.Subjects.Add(subject);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
