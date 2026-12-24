using Domain.Entities.Transactions;

namespace Application.Abstractions.Repositories;

public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);

    Task<Transaction?> GetWithActiveMovementsAsync(Guid transactionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetAffectedLedgerIdsAsync(Guid transactionId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, Guid>> GetLedgerIdsByGoalIdAsync(
        Guid transactionId,
        CancellationToken cancellationToken);
}
