namespace Application.Abstractions.Database;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<IUnitOfWorkTransaction> BeginLockedTransactionAsync(
        CancellationToken cancellationToken,
        params string[] lockKeys);
}
