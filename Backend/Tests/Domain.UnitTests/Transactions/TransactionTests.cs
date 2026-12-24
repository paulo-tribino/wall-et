using Domain.Constants;
using Domain.Entities.Transactions;
using Domain.Enums;
using Domain.Errors.Goals;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using SharedKernel;

namespace Domain.UnitTests.Transactions;

public sealed class TransactionTests
{
    private const string OriginalDescription = TransactionFixture.Description;
    private const decimal OriginalAmount = TransactionFixture.Amount;

    public static TheoryData<decimal> ExactAmounts => new()
    {
        0.0001m,
        123.4567m,
        123.456700000m,
        999_999_999_999_999.9999m
    };

    public static TheoryData<decimal> InexactAmounts => new()
    {
        0.00001m,
        123.45678m,
        999_999_999_999_999.99999m,
        1_000_000_000_000_000m,
        decimal.MaxValue
    };

    public static TheoryData<string?, decimal, DateTimeKind, string> InvalidValues => new()
    {
        { null, 1m, DateTimeKind.Utc, TransactionErrors.InvalidDescription.Code },
        { " ", 1m, DateTimeKind.Utc, TransactionErrors.InvalidDescription.Code },
        {
            new string('d', FinancialFieldLengths.Description + 1),
            1m,
            DateTimeKind.Utc,
            TransactionErrors.InvalidDescription.Code
        },
        { "Changed", 0m, DateTimeKind.Utc, TransactionErrors.InvalidAmount.Code },
        { "Changed", 123.45678m, DateTimeKind.Utc, TransactionErrors.InexactAmount.Code },
        { "Changed", 1_000_000_000_000_000m, DateTimeKind.Utc, TransactionErrors.InexactAmount.Code },
        { "Changed", decimal.MaxValue, DateTimeKind.Utc, TransactionErrors.InexactAmount.Code },
        { "Changed", 1m, DateTimeKind.Unspecified, TransactionErrors.InvalidTimestamp.Code }
    };

    [Fact]
    public void Create_ReturnsTransaction_WhenValuesAreValid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var occurredAt = DateTime.UtcNow;
        var description = new string('d', FinancialFieldLengths.Description);

        // Act
        var result = Transaction.Create(
            description,
            123.4567m,
            occurredAt,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var transaction = Assert.IsType<Transaction>(result.Value);

        Assert.NotEqual(Guid.Empty, transaction.Id);
        Assert.Equal(description, transaction.Description);
        Assert.Equal(123.4567m, transaction.Amount);
        Assert.Equal(occurredAt, transaction.OccurredAt);
        Assert.Equal(actorId, transaction.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, transaction.CreatedAt.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_ReturnsError_WhenDescriptionIsMissing(string? description)
    {
        // Arrange
        var occurredAt = DateTime.UtcNow;

        // Act
        var result = Transaction.Create(
            description!,
            1,
            occurredAt,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InvalidDescription, result.Error);
    }

    [Fact]
    public void Create_ReturnsError_WhenDescriptionIsTooLong()
    {
        // Arrange
        var description = new string('d', FinancialFieldLengths.Description + 1);

        // Act
        var result = Transaction.Create(
            description,
            1,
            DateTime.UtcNow,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InvalidDescription, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ReturnsError_WhenAmountIsNotPositive(int amount)
    {
        // Arrange
        var occurredAt = DateTime.UtcNow;

        // Act
        var result = Transaction.Create(
            "Transaction",
            amount,
            occurredAt,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InvalidAmount, result.Error);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_ReturnsError_WhenTimestampIsNotUtc(DateTimeKind kind)
    {
        // Arrange
        var occurredAt = DateTime.SpecifyKind(DateTime.Now, kind);

        // Act
        var result = Transaction.Create(
            "Transaction",
            1,
            occurredAt,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InvalidTimestamp, result.Error);
    }

    [Theory]
    [MemberData(nameof(ExactAmounts))]
    public void Create_RetainsAmount_WhenAmountIsExact(decimal amount)
    {
        // Arrange
        var occurredAt = DateTime.UtcNow;

        // Act
        var result = Transaction.Create(
            "Transaction",
            amount,
            occurredAt,
            null);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(amount, result.Value!.Amount);
    }

    [Theory]
    [MemberData(nameof(InexactAmounts))]
    public void Create_ReturnsError_WhenAmountIsInexact(decimal amount)
    {
        // Arrange
        var occurredAt = DateTime.UtcNow;

        // Act
        var result = Transaction.Create(
            "Transaction",
            amount,
            occurredAt,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InexactAmount, result.Error);
    }

    [Fact]
    public void AddLedgerMovement_AddsMovements_WhenLedgersDiffer()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var firstLedgerId = Guid.NewGuid();
        var secondLedgerId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();

        // Act
        var outgoing = transaction.AddLedgerMovement(
            firstLedgerId,
            categoryId,
            MovementType.Outflow,
            actorId);

        var incoming = transaction.AddLedgerMovement(
            secondLedgerId,
            null,
            MovementType.Inflow,
            actorId);

        // Assert
        Assert.True(outgoing.IsSuccess);
        Assert.True(incoming.IsSuccess);

        Assert.Equal([outgoing.Value!, incoming.Value!], transaction.LedgerMovements);
        Assert.All(transaction.LedgerMovements, movement => Assert.Equal(transaction.Id, movement.TransactionId));

        Assert.Equal(firstLedgerId, outgoing.Value!.LedgerId);
        Assert.Equal(categoryId, outgoing.Value.CategoryId);
        Assert.Equal(MovementType.Outflow, outgoing.Value.Type);
        Assert.Equal(actorId, outgoing.Value.CreatedBy);
    }

    [Fact]
    public void AddLedgerMovement_ReturnsError_WhenLedgerHasActiveMovement()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var existing = TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow);

        // Act
        var result = transaction.AddLedgerMovement(
            ledgerId,
            null,
            MovementType.Inflow,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMovementErrors.AlreadyExists, result.Error);
        Assert.Same(existing, Assert.Single(transaction.LedgerMovements));
    }

    [Fact]
    public void AddLedgerMovement_AddsMovement_WhenExistingMovementIsDeleted()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();

        TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow).Delete(null);

        // Act
        var result = transaction.AddLedgerMovement(
            ledgerId,
            null,
            MovementType.Inflow,
            null);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(2, transaction.LedgerMovements.Count);
        Assert.Same(result.Value, transaction.FindActiveLedgerMovement(ledgerId));
    }

    [Fact]
    public void AddLedgerMovement_AddsNothing_WhenTypeIsInvalid()
    {
        // Arrange
        var transaction = TransactionFixture.CreateTransaction();

        // Act
        var result = transaction.AddLedgerMovement(
            Guid.NewGuid(),
            null,
            (MovementType)99,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMovementErrors.InvalidType, result.Error);
        Assert.Empty(transaction.LedgerMovements);
    }

    [Fact]
    public void AddGoalMovement_AddsNothing_WhenTypeIsInvalid()
    {
        // Arrange
        var transaction = TransactionFixture.CreateTransaction();

        // Act
        var result = transaction.AddGoalMovement(
            Guid.NewGuid(),
            null,
            (MovementType)99,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(GoalMovementErrors.InvalidType, result.Error);
        Assert.Empty(transaction.GoalMovements);
    }

    [Fact]
    public void FindActiveLedgerMovement_ReturnsNull_WhenLedgerHasNoActiveMovement()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();

        TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow).Delete(null);

        // Act
        var deleted = transaction.FindActiveLedgerMovement(ledgerId);
        var unknown = transaction.FindActiveLedgerMovement(Guid.NewGuid());

        // Assert
        Assert.Null(deleted);
        Assert.Null(unknown);
    }

    [Theory]
    [InlineData(OriginalDescription, 0, 0, false)]
    [InlineData("Changed", 0, 0, true)]
    [InlineData(OriginalDescription, 1, 0, true)]
    [InlineData(OriginalDescription, 0, 1, true)]
    public void HasChanges_ReturnsWhetherAnyValueDiffers_WhenCompared(
        string description,
        int addedAmount,
        int addedDays,
        bool expected)
    {
        // Arrange
        var transaction = TransactionFixture.CreateTransaction();

        // Act
        var hasChanges = transaction.HasChanges(
            description,
            transaction.Amount + addedAmount,
            transaction.OccurredAt.AddDays(addedDays));

        // Assert
        Assert.Equal(expected, hasChanges);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void HasChanges_ReturnsTrue_WhenOnlyDateKindDiffers(DateTimeKind kind)
    {
        // Arrange
        var transaction = TransactionFixture.CreateTransaction();

        // Act
        var hasChanges = transaction.HasChanges(
            transaction.Description,
            transaction.Amount,
            DateTime.SpecifyKind(transaction.OccurredAt, kind));

        // Assert
        Assert.True(hasChanges);
    }

    [Fact]
    public void Update_ChangesValuesAndAudit_WhenValuesAreValid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var occurredAt = DateTime.UtcNow.AddDays(-1);
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            MovementType.Outflow);

        // Act
        var result = transaction.Update(
            "Changed",
            123.4567m,
            occurredAt,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("Changed", transaction.Description);
        Assert.Equal(123.4567m, transaction.Amount);
        Assert.Equal(occurredAt, transaction.OccurredAt);
        AssertUpdatedBy(actorId, transaction);
        Assert.Null(movement.UpdatedAt);
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Update_LeavesStateUnchanged_WhenValuesAreInvalid(
        string? description,
        decimal amount,
        DateTimeKind kind,
        string errorCode)
    {
        // Arrange
        var transaction = TransactionFixture.CreateTransaction();
        var originalOccurredAt = transaction.OccurredAt;

        // Act
        var result = transaction.Update(
            description!,
            amount,
            DateTime.SpecifyKind(originalOccurredAt.AddDays(1), kind),
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(errorCode, result.Error.Code);
        Assert.Equal(OriginalDescription, transaction.Description);
        Assert.Equal(OriginalAmount, transaction.Amount);
        Assert.Equal(originalOccurredAt, transaction.OccurredAt);
        Assert.Null(transaction.UpdatedAt);
        Assert.Null(transaction.UpdatedBy);
    }

    [Theory]
    [InlineData(MovementType.Outflow, MovementType.Inflow)]
    [InlineData(MovementType.Inflow, MovementType.Outflow)]
    public void ChangeType_InvertsAllActiveMovements_WhenTypeDiffers(MovementType original, MovementType changed)
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            original);
        var otherLedgerMovement = TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            changed);
        var goalMovement = TransactionFixture.AddGoalMovement(transaction, changed);

        // Act
        var result = transaction.ChangeType(
            ledgerId,
            changed,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        Assert.Equal(changed, movement.Type);
        Assert.Equal(original, otherLedgerMovement.Type);
        Assert.Equal(original, goalMovement.Type);

        AssertUpdatedBy(actorId, movement);
        AssertUpdatedBy(actorId, otherLedgerMovement);
        AssertUpdatedBy(actorId, goalMovement);
    }

    [Fact]
    public void ChangeType_SkipsDeletedMovements_WhenTypeDiffers()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var deletedLedgerMovement = TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            MovementType.Inflow);
        var deletedGoalMovement = TransactionFixture.AddGoalMovement(transaction, MovementType.Inflow);

        TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow);
        deletedLedgerMovement.Delete(null);
        deletedGoalMovement.Delete(null);

        // Act
        var result = transaction.ChangeType(
            ledgerId,
            MovementType.Inflow,
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(MovementType.Inflow, deletedLedgerMovement.Type);
        Assert.Null(deletedLedgerMovement.UpdatedAt);
        Assert.Equal(MovementType.Inflow, deletedGoalMovement.Type);
        Assert.Null(deletedGoalMovement.UpdatedAt);
    }

    [Fact]
    public void ChangeType_ChangesNothing_WhenTypeIsUnchanged()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow);
        var goalMovement = TransactionFixture.AddGoalMovement(transaction, MovementType.Inflow);

        // Act
        var result = transaction.ChangeType(
            ledgerId,
            MovementType.Outflow,
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(MovementType.Outflow, movement.Type);
        Assert.Null(movement.UpdatedAt);
        Assert.Equal(MovementType.Inflow, goalMovement.Type);
        Assert.Null(goalMovement.UpdatedAt);
    }

    [Fact]
    public void ChangeType_LeavesStateUnchanged_WhenTypeIsInvalid()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow);

        // Act
        var result = transaction.ChangeType(
            ledgerId,
            (MovementType)99,
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMovementErrors.InvalidType, result.Error);
        Assert.Equal(MovementType.Outflow, movement.Type);
        Assert.Null(movement.UpdatedAt);
    }

    [Fact]
    public void ChangeType_ReturnsNotFound_WhenLedgerHasNoActiveMovement()
    {
        // Arrange
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            MovementType.Outflow);

        // Act
        var result = transaction.ChangeType(
            Guid.NewGuid(),
            MovementType.Inflow,
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.NotFound, result.Error);
        Assert.Equal(MovementType.Outflow, movement.Type);
        Assert.Null(movement.UpdatedAt);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChangeCategory_ChangesOnlyLedgerMovement_WhenMovementExists(bool categorized)
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var ledgerId = Guid.NewGuid();
        Guid? categoryId = categorized ? Guid.NewGuid() : null;
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow);
        var otherLedgerMovement = TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            MovementType.Inflow);
        var goalMovement = TransactionFixture.AddGoalMovement(transaction, MovementType.Inflow);
        var otherLedgerCategoryId = otherLedgerMovement.CategoryId;
        var goalCategoryId = goalMovement.CategoryId;

        // Act
        var result = transaction.ChangeCategory(
            ledgerId,
            categoryId,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(categoryId, movement.CategoryId);
        AssertUpdatedBy(actorId, movement);

        Assert.Equal(otherLedgerCategoryId, otherLedgerMovement.CategoryId);
        Assert.Null(otherLedgerMovement.UpdatedAt);
        Assert.Equal(goalCategoryId, goalMovement.CategoryId);
        Assert.Null(goalMovement.UpdatedAt);
        Assert.Null(transaction.UpdatedAt);
    }

    [Fact]
    public void ChangeCategory_RefreshesAudit_WhenCategoryIsUnchanged()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow);
        var categoryId = movement.CategoryId;

        // Act
        var result = transaction.ChangeCategory(
            ledgerId,
            categoryId,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(categoryId, movement.CategoryId);
        AssertUpdatedBy(actorId, movement);
    }

    [Fact]
    public void ChangeCategory_ReturnsNotFound_WhenLedgerHasNoActiveMovement()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var movement = TransactionFixture.AddLedgerMovement(
            transaction,
            ledgerId,
            MovementType.Outflow);
        var categoryId = movement.CategoryId;

        movement.Delete(null);

        // Act
        var result = transaction.ChangeCategory(
            ledgerId,
            null,
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.NotFound, result.Error);
        Assert.Equal(categoryId, movement.CategoryId);
        Assert.Null(movement.UpdatedAt);
    }

    [Fact]
    public void Delete_DeletesTransactionAndMovements_WhenMovementsAreActive()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();

        TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            MovementType.Outflow);
        TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            MovementType.Inflow);
        TransactionFixture.AddGoalMovement(transaction, MovementType.Inflow);

        // Act
        transaction.Delete(actorId);

        // Assert
        AssertDeletedBy(actorId, transaction);

        Assert.Equal(2, transaction.LedgerMovements.Count);
        Assert.All(transaction.LedgerMovements, movement => AssertDeletedBy(actorId, movement));
        AssertDeletedBy(actorId, Assert.Single(transaction.GoalMovements));
    }

    [Fact]
    public void Delete_PreservesFirstDeletionAudit_WhenMovementsAreAlreadyDeleted()
    {
        // Arrange
        var firstActorId = Guid.NewGuid();
        var transaction = TransactionFixture.CreateTransaction();
        var ledgerMovement = TransactionFixture.AddLedgerMovement(
            transaction,
            Guid.NewGuid(),
            MovementType.Outflow);
        var goalMovement = TransactionFixture.AddGoalMovement(transaction, MovementType.Inflow);

        ledgerMovement.Delete(firstActorId);
        goalMovement.Delete(firstActorId);

        var ledgerMovementDeletedAt = ledgerMovement.DeletedAt;
        var goalMovementDeletedAt = goalMovement.DeletedAt;

        // Act
        transaction.Delete(Guid.NewGuid());

        // Assert
        Assert.Equal(firstActorId, ledgerMovement.DeletedBy);
        Assert.Equal(ledgerMovementDeletedAt, ledgerMovement.DeletedAt);
        Assert.Equal(firstActorId, goalMovement.DeletedBy);
        Assert.Equal(goalMovementDeletedAt, goalMovement.DeletedAt);
    }

    private static void AssertUpdatedBy(Guid actorId, AuditableEntity entity)
    {
        Assert.Equal(actorId, entity.UpdatedBy);
        Assert.Equal(DateTimeKind.Utc, entity.UpdatedAt!.Value.Kind);
    }

    private static void AssertDeletedBy(Guid actorId, AuditableEntity entity)
    {
        Assert.Equal(actorId, entity.DeletedBy);
        Assert.Equal(DateTimeKind.Utc, entity.DeletedAt!.Value.Kind);
    }
}
