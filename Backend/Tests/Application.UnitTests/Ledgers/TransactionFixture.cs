using Application.Abstractions.Repositories;
using Domain.Entities.Goals;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using NSubstitute;

namespace Application.UnitTests.Ledgers;

internal static class TransactionFixture
{
    public const string Description = "Original";
    public const decimal Amount = 25m;

    public static Transaction CreateTransaction(
        Ledger ledger,
        Guid creatorId,
        Guid? categoryId = null)
    {
        var transaction = Transaction.Create(
            Description,
            Amount,
            new DateTime(
                2026,
                12,
                1,
                10,
                0,
                0,
                DateTimeKind.Utc),
            creatorId).Value!;

        transaction.AddLedgerMovement(
            ledger.Id,
            categoryId,
            MovementType.Outflow,
            creatorId);

        return transaction;
    }

    public static LedgerMovement AddLedgerMovement(
        Transaction transaction,
        Ledger ledger,
        Guid creatorId)
    {
        return transaction.AddLedgerMovement(
            ledger.Id,
            null,
            MovementType.Inflow,
            creatorId).Value!;
    }

    public static GoalMovement AddGoalMovement(
        ITransactionRepository transactionRepository,
        Transaction transaction,
        Ledger owningLedger,
        Guid creatorId)
    {
        var goalId = Guid.NewGuid();

        transactionRepository
            .GetLedgerIdsByGoalIdAsync(transaction.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, Guid> { [goalId] = owningLedger.Id });

        return transaction.AddGoalMovement(
            goalId,
            null,
            MovementType.Inflow,
            creatorId).Value!;
    }
}
