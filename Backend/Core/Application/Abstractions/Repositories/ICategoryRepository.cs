namespace Application.Abstractions.Repositories;

public interface ICategoryRepository
{
    Task<bool> IsAvailableForLedgerAsync(
        Guid categoryId,
        Guid ledgerId,
        CancellationToken cancellationToken);
}
