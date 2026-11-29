using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

/// <summary>
/// Infrastructure-only base for the small set of EF Core operations shared by
/// domain-specific repositories. It is not exposed to the Application layer;
/// handlers depend on domain repository contracts, and commits belong to IUnitOfWork.
/// </summary>
internal abstract class Repository<T> where T : class
{
    protected Repository(AppDbContext db) => Db = db;

    protected AppDbContext Db { get; }
    protected DbSet<T> Set => Db.Set<T>();

    public virtual Task<T?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Set.FindAsync(new object[] { id }, ct).AsTask();

    public virtual Task AddAsync(T entity, CancellationToken ct = default)
    {
        Set.Add(entity);
        return Task.CompletedTask;
    }

    public virtual Task AddRangeAsync(IEnumerable<T> entities, CancellationToken ct = default)
    {
        Set.AddRange(entities);
        return Task.CompletedTask;
    }
}
