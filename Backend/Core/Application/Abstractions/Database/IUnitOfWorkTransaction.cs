namespace Application.Abstractions.Database;

public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task AcquireLocksAsync(
        CancellationToken cancellationToken,
        params string[] lockKeys);

    Task CommitAsync(CancellationToken cancellationToken);
}
