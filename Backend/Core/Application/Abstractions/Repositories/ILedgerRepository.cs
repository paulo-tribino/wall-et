using Domain.Entities.Ledgers;

namespace Application.Abstractions.Repositories;

public interface ILedgerRepository
{
    Task AddAsync(Ledger ledger, CancellationToken cancellationToken);

    Task<Ledger?> GetWithMembersAsync(Guid ledgerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Ledger>> GetWithMembersForUserAsync(Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetActiveLedgerIdsForUserAsync(Guid userId, CancellationToken cancellationToken);
}
