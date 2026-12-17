using Domain.Entities.Goals;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using Domain.Errors.Goals;

namespace Domain.UnitTests.Goals;

public sealed class GoalMovementTests
{
    [Fact]
    public void Create_RetainsSharedTransaction_WhenLedgerFundsGoal()
    {
        // Arrange
        var transaction = Transaction.Create(
            "Transfer",
            123.4567m,
            DateTime.UtcNow,
            null).Value!;

        // Act
        var outgoing = LedgerMovement.Create(
            Guid.NewGuid(),
            transaction.Id,
            null,
            MovementType.Outflow,
            null);

        var incoming = GoalMovement.Create(
            Guid.NewGuid(),
            transaction.Id,
            null,
            MovementType.Inflow,
            null);

        // Assert
        Assert.True(outgoing.IsSuccess);
        Assert.True(incoming.IsSuccess);

        Assert.Equal(transaction.Id, outgoing.Value!.TransactionId);
        Assert.Equal(transaction.Id, incoming.Value!.TransactionId);
        Assert.Equal(MovementType.Outflow, outgoing.Value.Type);
        Assert.Equal(MovementType.Inflow, incoming.Value.Type);
        Assert.Equal(123.4567m, transaction.Amount);
    }

    [Theory]
    [InlineData(MovementType.Inflow, true)]
    [InlineData(MovementType.Outflow, false)]
    public void Create_RetainsReferencesAndAudit_WhenValuesAreValid(MovementType type, bool categorized)
    {
        // Arrange
        var goalId = Guid.NewGuid();
        var transactionId = Guid.NewGuid();
        Guid? categoryId = categorized ? Guid.NewGuid() : null;
        var actorId = Guid.NewGuid();

        // Act
        var result = GoalMovement.Create(
            goalId,
            transactionId,
            categoryId,
            type,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var movement = Assert.IsType<GoalMovement>(result.Value);

        Assert.NotEqual(Guid.Empty, movement.Id);
        Assert.Equal(7, movement.Id.Version);
        Assert.Equal(goalId, movement.GoalId);
        Assert.Equal(transactionId, movement.TransactionId);
        Assert.Equal(categoryId, movement.CategoryId);
        Assert.Equal(type, movement.Type);
        Assert.Equal(actorId, movement.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, movement.CreatedAt.Kind);
    }

    [Fact]
    public void Create_ReturnsError_WhenMovementTypeIsInvalid()
    {
        // Arrange
        var type = (MovementType)99;

        // Act
        var result = GoalMovement.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            type,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(GoalMovementErrors.InvalidType, result.Error);
    }
}
