using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Errors.Transactions;
using SharedKernel;

namespace Domain.Services;

public static class TransactionPermissionService
{
    /// <summary>
    /// Requires the actor to have rights over every active movement in <paramref name="activeLedgers" />. A goal
    /// movement counts toward the ledger that owns the goal. Movements of deleted ledgers are not checked.
    /// </summary>
    public static Result EnsureCanChangeEveryMovement(
        Transaction transaction,
        IReadOnlyCollection<Ledger> activeLedgers,
        IReadOnlyDictionary<Guid, Guid> ledgerIdsByGoalId,
        Guid actorId)
    {
        var ledgerMovementCreators = transaction.LedgerMovements
            .Where(movement => !movement.DeletedAt.HasValue)
            .Select(movement => (movement.LedgerId, movement.CreatedBy));

        var goalMovementCreators = transaction.GoalMovements
            .Where(movement => !movement.DeletedAt.HasValue)
            .Select(movement => (LedgerId: ledgerIdsByGoalId[movement.GoalId], movement.CreatedBy));

        var creatorsByLedger = ledgerMovementCreators
            .Concat(goalMovementCreators)
            .ToLookup(movement => movement.LedgerId, movement => movement.CreatedBy);

        var canChangeEveryMovement = activeLedgers.All(ledger =>
            creatorsByLedger[ledger.Id].All(creatorId =>
                ledger.EnsureCanChangeMovement(actorId, creatorId).IsSuccess));

        if (!canChangeEveryMovement)
        {
            return Result.Failure(TransactionErrors.Forbidden);
        }

        return Result.Success();
    }
}
