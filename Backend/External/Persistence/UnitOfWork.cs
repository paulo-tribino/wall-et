using Application.Abstractions.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Persistence;

internal sealed partial class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _dbContext;
    private IDbContextTransaction? _activeTransaction;

    public UnitOfWork(ApplicationDbContext context)
    {
        _dbContext = context;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IUnitOfWorkTransaction> BeginLockedTransactionAsync(
        string lockKey,
        CancellationToken cancellationToken)
    {
        if (_activeTransaction is not null)
        {
            throw new InvalidOperationException("A transaction is already active for this unit of work.");
        }

        var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        _activeTransaction = transaction;

        try
        {
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
                cancellationToken);

            return new LockedTransaction(this, transaction);
        }
        catch
        {
            await RollbackTransactionAsync(transaction);
            throw;
        }
    }

    private async Task CommitTransactionAsync(
        IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        if (!ReferenceEquals(_activeTransaction, transaction))
        {
            throw new InvalidOperationException("The transaction is no longer active.");
        }

        try
        {
            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await RollbackTransactionAsync(transaction);
            throw;
        }

        _activeTransaction = null;
    }

    private async Task RollbackTransactionAsync(IDbContextTransaction transaction)
    {
        if (!ReferenceEquals(_activeTransaction, transaction))
        {
            return;
        }

        _activeTransaction = null;

        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        finally
        {
            await transaction.DisposeAsync();
        }
    }
}
