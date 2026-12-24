using Domain.Enums;
using Domain.Errors.Transactions;
using Domain.Services;
using Domain.UnitTests.Ledgers;
using Domain.UnitTests.Transactions;

namespace Domain.UnitTests.Services;

public sealed class TransactionPermissionServiceTests
{
    private readonly Guid _actorId = Guid.NewGuid();

    [Fact]
    public void EnsureCanChangeEveryMovement_ReturnsSuccess_WhenActorOwnsEveryLedger()
    {
        // Arrange
        var first = LedgerFixture.CreateLedger(_actorId);
        var second = LedgerFixture.CreateLedger(_actorId);
        var transaction = TransactionFixture.CreateTransaction();
        transaction.AddLedgerMovement(first.Id, null, MovementType.Outflow, Guid.NewGuid());
        transaction.AddLedgerMovement(second.Id, null, MovementType.Inflow, Guid.NewGuid());

        // Act
        var result = TransactionPermissionService.EnsureCanChangeEveryMovement(
            transaction,
            [first, second],
            new Dictionary<Guid, Guid>(),
            _actorId);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void EnsureCanChangeEveryMovement_ReturnsForbidden_WhenActorLacksRightsOverGoalMovement()
    {
        // Arrange
        var ledger = LedgerFixture.CreateLedger(_actorId);
        var goalLedger = LedgerFixture.CreateLedger(Guid.NewGuid());
        var goalId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        transaction.AddLedgerMovement(ledger.Id, null, MovementType.Outflow, _actorId);
        transaction.AddGoalMovement(goalId, null, MovementType.Inflow, Guid.NewGuid());

        // Act
        var result = TransactionPermissionService.EnsureCanChangeEveryMovement(
            transaction,
            [ledger, goalLedger],
            new Dictionary<Guid, Guid> { [goalId] = goalLedger.Id },
            _actorId);

        // Assert
        Assert.Equal(TransactionErrors.Forbidden, result.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnsureCanChangeEveryMovement_ReturnsForbidden_WhenActorLacksRightsInAnotherLedger(bool isMember)
    {
        // Arrange
        var ledger = LedgerFixture.CreateLedger(_actorId);
        var ownerId = Guid.NewGuid();
        var otherLedger = LedgerFixture.CreateLedger(ownerId);
        if (isMember)
        {
            otherLedger.AddMember(
                _actorId,
                LedgerRole.Member,
                ownerId);
        }

        var transaction = TransactionFixture.CreateTransaction();
        transaction.AddLedgerMovement(ledger.Id, null, MovementType.Outflow, _actorId);
        transaction.AddLedgerMovement(otherLedger.Id, null, MovementType.Inflow, ownerId);

        // Act
        var result = TransactionPermissionService.EnsureCanChangeEveryMovement(
            transaction,
            [ledger, otherLedger],
            new Dictionary<Guid, Guid>(),
            _actorId);

        // Assert
        Assert.Equal(TransactionErrors.Forbidden, result.Error);
    }

    [Fact]
    public void EnsureCanChangeEveryMovement_ReturnsForbidden_WhenAnotherUserRecordedGoalMovementInSameLedger()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedger(ownerId);

        ledger.AddMember(
            _actorId,
            LedgerRole.Member,
            ownerId);

        var goalId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        transaction.AddLedgerMovement(ledger.Id, null, MovementType.Outflow, _actorId);
        transaction.AddGoalMovement(goalId, null, MovementType.Inflow, ownerId);

        // Act
        var result = TransactionPermissionService.EnsureCanChangeEveryMovement(
            transaction,
            [ledger],
            new Dictionary<Guid, Guid> { [goalId] = ledger.Id },
            _actorId);

        // Assert
        Assert.Equal(TransactionErrors.Forbidden, result.Error);
    }

    [Fact]
    public void EnsureCanChangeEveryMovement_ReturnsSuccess_WhenOtherLedgerIsNotActive()
    {
        // Arrange
        var ledger = LedgerFixture.CreateLedger(_actorId);
        var transaction = TransactionFixture.CreateTransaction();
        transaction.AddLedgerMovement(ledger.Id, null, MovementType.Outflow, _actorId);
        transaction.AddLedgerMovement(Guid.NewGuid(), null, MovementType.Inflow, Guid.NewGuid());

        // Act
        var result = TransactionPermissionService.EnsureCanChangeEveryMovement(
            transaction,
            [ledger],
            new Dictionary<Guid, Guid>(),
            _actorId);

        // Assert
        Assert.True(result.IsSuccess);
    }
}
