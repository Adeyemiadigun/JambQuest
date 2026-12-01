using JamQuest.Application.Interfaces;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace JamQuest.Infrastructure;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    private IDbContextTransaction? _activeTransaction;
    private bool _managedByExecutionStrategy;

    public UnitOfWork(AppDbContext db) => _db = db;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);

    public async Task<int> CommitAsync(CancellationToken ct = default)
    {
        var affected = await _db.SaveChangesAsync(ct);

        // When inside ExecuteInTransactionAsync, the strategy wrapper owns transaction commit/rollback.
        if (_activeTransaction is not null && !_managedByExecutionStrategy)
        {
            await _activeTransaction.CommitAsync(ct);
            await _activeTransaction.DisposeAsync();
            _activeTransaction = null;
        }

        return affected;
    }

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken ct = default) =>
        ExecuteInTransactionAsync(async token =>
        {
            await operation(token);
            return true;
        }, ct);

    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken ct = default)
    {
        if (_activeTransaction is not null)
            throw new InvalidOperationException("A transaction is already active for this unit of work.");

        var strategy = _db.Database.CreateExecutionStrategy();
        var attempt = 0;

        return strategy.ExecuteAsync(async () =>
        {
            if (attempt++ > 0)
            {
                // Clear partially-tracked entities from any failed prior attempt before retrying.
                _db.ChangeTracker.Clear();
            }

            _managedByExecutionStrategy = true;
            IDbContextTransaction? transaction = null;
            var committed = false;

            try
            {
                transaction = await _db.Database.BeginTransactionAsync(ct);
                _activeTransaction = transaction;

                var result = await operation(ct);
                await transaction.CommitAsync(ct);
                committed = true;
                return result;
            }
            finally
            {
                if (transaction is not null)
                {
                    if (!committed)
                    {
                        try
                        {
                            await transaction.RollbackAsync(CancellationToken.None);
                        }
                        catch
                        {
                            // Underlying connection may already be broken on transient failure; safe to ignore during cleanup.
                        }
                    }

                    try
                    {
                        await transaction.DisposeAsync();
                    }
                    catch
                    {
                        // Ignore dispose error on already-broken transport.
                    }
                }

                _activeTransaction = null;
                _managedByExecutionStrategy = false;
            }
        });
    }
}
