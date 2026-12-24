using Domain.Entities.Goals;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;

namespace Domain.UnitTests.Transactions;

internal static class TransactionFixture
{
    public const string Description = "Original";
    public const decimal Amount = 10m;

    public static Transaction CreateTransaction(
        Guid? creatorId = null,
        decimal amount = Amount)
    {
        return Transaction.Create(
            Description,
            amount,
            DateTime.UtcNow,
            creatorId ?? Guid.NewGuid()).Value!;
    }

    public static LedgerMovement AddLedgerMovement(
        Transaction transaction,
        Guid ledgerId,
        MovementType type)
    {
        return transaction.AddLedgerMovement(
            ledgerId,
            Guid.NewGuid(),
            type,
            Guid.NewGuid()).Value!;
    }

    public static GoalMovement AddGoalMovement(Transaction transaction, MovementType type)
    {
        return transaction.AddGoalMovement(
            Guid.NewGuid(),
            Guid.NewGuid(),
            type,
            Guid.NewGuid()).Value!;
    }
}
