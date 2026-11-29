using JamQuest.Application.Interfaces;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace JamQuest.Infrastructure;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    private IDbContextTransaction? _activeTransaction;
    private Transaction? _activeTransactionWrapper;

    public UnitOfWork(AppDbContext db) => _db = db;

    public async Task<int> CommitAsync(CancellationToken ct = default)
    {
        var affected = await _db.SaveChangesAsync(ct);

        if (_activeTransactionWrapper is not null)
            await _activeTransactionWrapper.CommitAsync(ct);

        return affected;
    }

    public async Task<ITransaction> BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_activeTransaction is not null)
            throw new InvalidOperationException("A transaction is already active for this unit of work.");

        _activeTransaction = await _db.Database.BeginTransactionAsync(ct);
        _activeTransactionWrapper = new Transaction(_activeTransaction, ClearActiveTransaction);
        return _activeTransactionWrapper;
    }

    private void ClearActiveTransaction()
    {
        _activeTransaction = null;
        _activeTransactionWrapper = null;
    }

    private sealed class Transaction : ITransaction
    {
        private readonly IDbContextTransaction _transaction;
        private readonly Action _onCompleted;
        private bool _completed;

        public Transaction(IDbContextTransaction transaction, Action onCompleted)
        {
            _transaction = transaction;
            _onCompleted = onCompleted;
        }

        public async Task CommitAsync(CancellationToken ct = default)
        {
            if (_completed) return;

            await _transaction.CommitAsync(ct);
            _completed = true;
            _onCompleted();
        }

        public async Task RollbackAsync(CancellationToken ct = default)
        {
            if (_completed) return;

            await _transaction.RollbackAsync(ct);
            _completed = true;
            _onCompleted();
        }

        public async ValueTask DisposeAsync()
        {
            if (!_completed)
            {
                await _transaction.RollbackAsync();
                _completed = true;
                _onCompleted();
            }

            await _transaction.DisposeAsync();
        }
    }
}
