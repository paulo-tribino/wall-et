using Application.Abstractions.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SharedKernel.Extensions;

namespace Persistence.UnitsOfWork;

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
        CancellationToken cancellationToken,
        params string[] lockKeys)
    {
        if (lockKeys.IsNullOrEmpty())
        {
            throw new ArgumentException("At least one non-empty lock key is required.", nameof(lockKeys));
        }

        if (_activeTransaction is not null)
        {
            throw new InvalidOperationException("A transaction is already active for this unit of work.");
        }

        var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        _activeTransaction = transaction;

        try
        {
            await AcquireLocksAsync(
                transaction,
                lockKeys,
                cancellationToken);

            return new LockedTransaction(this, transaction);
        }
        catch
        {
            await RollbackTransactionAsync(transaction);
            throw;
        }
    }

    private async Task AcquireLocksAsync(
        IDbContextTransaction transaction,
        string[] lockKeys,
        CancellationToken cancellationToken)
    {
        if (!ReferenceEquals(_activeTransaction, transaction))
        {
            throw new InvalidOperationException("The transaction is no longer active.");
        }

        foreach (var lockKey in lockKeys.Distinct(StringComparer.Ordinal))
        {
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
                cancellationToken);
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
