namespace Application.Abstractions.Database;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<IUnitOfWorkTransaction> BeginLockedTransactionAsync(
        string lockKey,
        CancellationToken cancellationToken);
}
