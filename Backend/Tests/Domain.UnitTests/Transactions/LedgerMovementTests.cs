using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using Domain.Errors.Ledgers;

namespace Domain.UnitTests.Transactions;

public sealed class LedgerMovementTests
{
    [Fact]
    public void Create_RetainsReferences_WhenTransactionHasMultipleMovements()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var transaction = Transaction.Create(
            "Transfer",
            123.4567m,
            DateTime.UtcNow,
            actorId).Value!;

        var firstLedgerId = Guid.NewGuid();
        var secondLedgerId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        // Act
        var outgoing = LedgerMovement.Create(
            firstLedgerId,
            transaction.Id,
            categoryId,
            MovementType.Outflow,
            actorId);

        var incoming = LedgerMovement.Create(
            secondLedgerId,
            transaction.Id,
            null,
            MovementType.Inflow,
            actorId);

        // Assert
        Assert.True(outgoing.IsSuccess);
        Assert.True(incoming.IsSuccess);

        Assert.NotEqual(Guid.Empty, outgoing.Value!.Id);
        Assert.NotEqual(Guid.Empty, incoming.Value!.Id);

        Assert.Equal(transaction.Id, outgoing.Value.TransactionId);
        Assert.Equal(transaction.Id, incoming.Value.TransactionId);
        Assert.Equal(firstLedgerId, outgoing.Value.LedgerId);
        Assert.Equal(secondLedgerId, incoming.Value.LedgerId);
        Assert.Equal(categoryId, outgoing.Value.CategoryId);
        Assert.Null(incoming.Value.CategoryId);
        Assert.Equal(MovementType.Outflow, outgoing.Value.Type);
        Assert.Equal(MovementType.Inflow, incoming.Value.Type);
        Assert.Equal(actorId, outgoing.Value.CreatedBy);
        Assert.Equal(actorId, incoming.Value.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, outgoing.Value.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, incoming.Value.CreatedAt.Kind);
    }

    [Fact]
    public void Create_ReturnsError_WhenMovementTypeIsInvalid()
    {
        // Arrange
        var type = (MovementType)99;

        // Act
        var result = LedgerMovement.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            type,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMovementErrors.InvalidType, result.Error);
    }
}
