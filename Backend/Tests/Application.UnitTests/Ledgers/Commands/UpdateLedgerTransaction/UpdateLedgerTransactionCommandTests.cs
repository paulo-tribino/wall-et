using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Ledgers.Commands.UpdateLedgerTransaction;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using Domain.Errors.Categories;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SharedKernel;

namespace Application.UnitTests.Ledgers.Commands.UpdateLedgerTransaction;

public sealed class UpdateLedgerTransactionCommandTests
{
    private const string OriginalDescription = TransactionFixture.Description;

    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly ITransactionRepository _transactionRepository = Substitute.For<ITransactionRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUnitOfWorkTransaction _databaseTransaction = Substitute.For<IUnitOfWorkTransaction>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();
    private readonly UpdateLedgerTransactionCommandHandler _handler;

    public UpdateLedgerTransactionCommandTests()
    {
        _unitOfWork
            .BeginLockedTransactionAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>())
            .Returns(_databaseTransaction);

        _userRepository
            .ExistsByIdAsync(_actorId, Arg.Any<CancellationToken>())
            .Returns(true);

        _ledgerRepository
            .GetManyWithMembersAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Ledger>());

        _transactionRepository
            .GetAffectedLedgerIdsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Guid>());

        _transactionRepository
            .GetLedgerIdsByGoalIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, Guid>());

        _handler = new UpdateLedgerTransactionCommandHandler(
            _userRepository,
            _ledgerRepository,
            _transactionRepository,
            _categoryRepository,
            _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_AcquiresUserLockThenSortedLedgerLocks_BeforeLoadingEntities()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var otherLedger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var goalLedger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);

        TransactionFixture.AddLedgerMovement(
            transaction,
            otherLedger,
            _actorId);

        TransactionFixture.AddGoalMovement(
            _transactionRepository,
            transaction,
            goalLedger,
            _actorId);

        SetupReads(
            transaction,
            ledger,
            otherLedger,
            goalLedger);

        var expectedKeys = new[] { ledger.Id, otherLedger.Id, goalLedger.Id }
            .Select(LedgerLock.GetKey)
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Discovered in reverse key order, to prove that the handler sorts them.
        var discoveredIds = new[] { ledger.Id, otherLedger.Id, goalLedger.Id }
            .OrderByDescending(LedgerLock.GetKey, StringComparer.Ordinal)
            .ToArray();

        _transactionRepository
            .GetAffectedLedgerIdsAsync(transaction.Id, cancellationToken)
            .Returns(discoveredIds);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Received.InOrder(() =>
        {
            _unitOfWork.BeginLockedTransactionAsync(
                cancellationToken,
                Arg.Is<string[]>(keys => keys.SequenceEqual(new[] { UserLock.GetKey(_actorId) })));
            _userRepository.ExistsByIdAsync(_actorId, cancellationToken);
            _transactionRepository.GetAffectedLedgerIdsAsync(transaction.Id, cancellationToken);
            _databaseTransaction.AcquireLocksAsync(
                cancellationToken,
                Arg.Is<string[]>(keys => keys.SequenceEqual(expectedKeys)));
            _ledgerRepository.GetManyWithMembersAsync(
                Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.ToHashSet().SetEquals(discoveredIds)),
                cancellationToken);
            _transactionRepository.GetWithActiveMovementsAsync(transaction.Id, cancellationToken);
            _transactionRepository.GetLedgerIdsByGoalIdAsync(transaction.Id, cancellationToken);
            _databaseTransaction.CommitAsync(cancellationToken);
            _databaseTransaction.DisposeAsync();
        });
        await _databaseTransaction
            .Received(1)
            .AcquireLocksAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>());
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_LocksRequestedLedger_WhenTransactionIsUnknown()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupLedgers(ledger);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.NotFound, result);
        await _databaseTransaction.Received(1).AcquireLocksAsync(
            cancellationToken,
            Arg.Is<string[]>(keys => keys.SequenceEqual(new[] { LedgerLock.GetKey(ledger.Id) })));
    }

    [Fact]
    public async Task HandleAsync_ReturnsUserNotFound_WhenActorIsNotActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(false);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(UserErrors.NotFound, result);
        Assert.Equal(OriginalDescription, transaction.Description);
        Assert.Empty(_ledgerRepository.ReceivedCalls());
        Assert.Empty(_transactionRepository.ReceivedCalls());
    }

    [Fact]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenLedgerIsUnknownOrDeleted()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(LedgerErrors.NotFound, result);
        Assert.Equal(OriginalDescription, transaction.Description);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenActorIsNotMember(bool transactionExists)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, null);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupLedgers(ledger);

        if (transactionExists)
        {
            SetupReads(transaction, ledger);
        }

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(LedgerErrors.NotFound, result);
        Assert.Equal(OriginalDescription, transaction.Description);
    }

    [Fact]
    public async Task HandleAsync_ReturnsTransactionNotFound_WhenTransactionIsNotInLedger()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var otherLedger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(otherLedger, _actorId);
        SetupReads(transaction, ledger, otherLedger);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.NotFound, result);
        Assert.Equal(OriginalDescription, transaction.Description);
    }

    [Fact]
    public async Task HandleAsync_ReturnsTransactionNotFound_WhenTransactionWasDeletedBeforeLocking()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        // Discovered before locking, but no longer returned by the read that follows.
        _transactionRepository
            .GetWithActiveMovementsAsync(transaction.Id, cancellationToken)
            .Returns((Transaction?)null);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.NotFound, result);
        Assert.Equal(OriginalDescription, transaction.Description);
    }

    [Fact]
    public async Task HandleAsync_ReturnsForbidden_WhenMemberDidNotRecordTransaction()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Member);
        var transaction = TransactionFixture.CreateTransaction(ledger, _otherUserId);
        SetupReads(transaction, ledger);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.Forbidden, result);
        Assert.Equal(OriginalDescription, transaction.Description);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public async Task HandleAsync_ReturnsInvalidTimestamp_WhenOnlyDateKindDiffers(DateTimeKind kind)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        var command = CreateCommand(ledger, transaction) with
        {
            OccurredAt = DateTime.SpecifyKind(transaction.OccurredAt, kind)
        };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.InvalidTimestamp, result);
    }

    [Fact]
    public async Task HandleAsync_UpdatesTransaction_WhenMemberRecordedIt()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Member);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.Equal("Changed", transaction.Description);
    }

    [Fact]
    public async Task HandleAsync_ReturnsForbidden_WhenActorLacksRightsInLedgerOwningGoal()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var goalLedger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Member);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        TransactionFixture.AddGoalMovement(
            _transactionRepository,
            transaction,
            goalLedger,
            _otherUserId);

        SetupReads(transaction, ledger, goalLedger);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.Forbidden, result);
        Assert.Equal(OriginalDescription, transaction.Description);
    }

    [Fact]
    public async Task HandleAsync_UpdatesEveryMovement_WhenAffectedLedgerIsDeleted()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var deletedLedger = LedgerFixture.CreateLedgerFor(_actorId, null);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        var deletedLedgerMovement = TransactionFixture.AddLedgerMovement(transaction, deletedLedger, _otherUserId);
        SetupReads(transaction, ledger, deletedLedger);
        SetupLedgers(ledger);

        var command = CreateCommand(ledger, transaction) with { Type = MovementType.Inflow };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.Equal(MovementType.Outflow, deletedLedgerMovement.Type);
    }

    [Fact]
    public async Task HandleAsync_InvertsEveryMovement_WhenTypeChanges()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var otherLedger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        var otherMovement = TransactionFixture.AddLedgerMovement(transaction, otherLedger, _otherUserId);
        var goalMovement = TransactionFixture.AddGoalMovement(
            _transactionRepository,
            transaction,
            otherLedger,
            _otherUserId);
        SetupReads(transaction, ledger, otherLedger);

        var command = CreateCommand(ledger, transaction) with { Type = MovementType.Inflow };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.Equal(MovementType.Inflow, transaction.FindActiveLedgerMovement(ledger.Id)!.Type);
        Assert.Equal(MovementType.Outflow, otherMovement.Type);
        Assert.Equal(MovementType.Outflow, goalMovement.Type);
    }

    [Fact]
    public async Task HandleAsync_ReturnsForbidden_WhenOnlyTypeChangesWithoutRightsInAnotherLedger()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var otherLedger = LedgerFixture.CreateLedgerFor(_actorId, null);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        var otherMovement = TransactionFixture.AddLedgerMovement(transaction, otherLedger, _otherUserId);
        SetupReads(transaction, ledger, otherLedger);

        var command = CreateCommand(ledger, transaction) with { Type = MovementType.Inflow };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.Forbidden, result);
        Assert.Equal(MovementType.Outflow, transaction.FindActiveLedgerMovement(ledger.Id)!.Type);
        Assert.Equal(MovementType.Inflow, otherMovement.Type);
    }

    [Fact]
    public async Task HandleAsync_ChangesOnlyThisCategory_WhenActorLacksRightsInAnotherLedger()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var categoryId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var otherLedger = LedgerFixture.CreateLedgerFor(_actorId, null);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        var otherMovement = TransactionFixture.AddLedgerMovement(transaction, otherLedger, _otherUserId);
        SetupReads(transaction, ledger, otherLedger);

        _categoryRepository
            .IsAvailableForLedgerAsync(
                categoryId,
                ledger.Id,
                cancellationToken)
            .Returns(true);

        var command = CreateCommand(ledger, transaction) with { CategoryId = categoryId };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.Equal(categoryId, transaction.FindActiveLedgerMovement(ledger.Id)!.CategoryId);
        Assert.Null(otherMovement.CategoryId);
        Assert.Null(transaction.UpdatedAt);
    }

    [Fact]
    public async Task HandleAsync_ReturnsCategoryNotAvailable_WhenNewCategoryIsIneligible()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        // Act
        var result = await _handler.HandleAsync(
            CreateCommand(ledger, transaction) with { Description = "Changed", CategoryId = Guid.NewGuid() },
            cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(CategoryErrors.NotAvailable, result);
        Assert.Equal(OriginalDescription, transaction.Description);
        Assert.Null(transaction.FindActiveLedgerMovement(ledger.Id)!.CategoryId);
    }

    [Fact]
    public async Task HandleAsync_KeepsCategoryWithoutCheckingIt_WhenCategoryIsUnchanged()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var categoryId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId, categoryId);
        SetupReads(transaction, ledger);

        var command = CreateCommand(ledger, transaction) with { Description = "Changed" };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.Equal("Changed", transaction.Description);
        Assert.Equal(categoryId, transaction.FindActiveLedgerMovement(ledger.Id)!.CategoryId);
        Assert.Empty(_categoryRepository.ReceivedCalls());
    }

    [Fact]
    public async Task HandleAsync_ClearsCategory_WhenCategoryIsOmitted()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var categoryId = Guid.NewGuid();
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId, categoryId);
        SetupReads(transaction, ledger);

        var command = CreateCommand(ledger, transaction) with { CategoryId = null };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.Null(transaction.FindActiveLedgerMovement(ledger.Id)!.CategoryId);
        Assert.Empty(_categoryRepository.ReceivedCalls());
    }

    [Fact]
    public async Task HandleAsync_DoesNotCheckCategory_WhenPermissionIsMissing()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Member);
        var transaction = TransactionFixture.CreateTransaction(ledger, _otherUserId);
        SetupReads(transaction, ledger);

        var command = CreateCommand(ledger, transaction) with { CategoryId = Guid.NewGuid() };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.Forbidden, result);
        Assert.Empty(_categoryRepository.ReceivedCalls());
    }

    [Fact]
    public async Task HandleAsync_ReturnsDomainError_WhenAmountIsInvalid()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        // Act
        var result = await _handler.HandleAsync(
            CreateCommand(ledger, transaction) with { Amount = 0.00001m, Type = MovementType.Inflow },
            cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.InexactAmount, result);
        Assert.Equal(TransactionFixture.Amount, transaction.Amount);
        Assert.Equal(MovementType.Outflow, transaction.FindActiveLedgerMovement(ledger.Id)!.Type);
    }

    [Fact]
    public async Task HandleAsync_KeepsSameValues_WhenUpdateIsReplayed()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var otherLedger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _otherUserId);
        var movement = transaction.FindActiveLedgerMovement(ledger.Id)!;
        var otherMovement = TransactionFixture.AddLedgerMovement(transaction, otherLedger, _otherUserId);
        SetupReads(transaction, ledger, otherLedger);

        var command = CreateCommand(ledger, transaction) with
        {
            Description = "Changed",
            Amount = 30m,
            OccurredAt = transaction.OccurredAt.AddDays(1),
            Type = MovementType.Inflow
        };

        // Act
        var first = await _handler.HandleAsync(command, cancellationToken);
        var firstUpdatedAt = movement.UpdatedAt;
        var replay = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(first.IsSuccess);
        Assert.True(replay.IsSuccess);
        Assert.Equal(command.Description, transaction.Description);
        Assert.Equal(command.Amount, transaction.Amount);
        Assert.Equal(command.OccurredAt, transaction.OccurredAt);
        Assert.Equal(MovementType.Inflow, movement.Type);
        Assert.Equal(MovementType.Outflow, otherMovement.Type);
        Assert.Equal(_actorId, movement.UpdatedBy);
        Assert.True(movement.UpdatedAt >= firstUpdatedAt);
        await _databaseTransaction.Received(2).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_RollsBack_WhenTransactionReadFails()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        _transactionRepository
            .GetWithActiveMovementsAsync(transaction.Id, cancellationToken)
            .ThrowsAsync(new InvalidOperationException());

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken));

        // Assert
        await _databaseTransaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await _databaseTransaction.Received(1).DisposeAsync();
    }

    private void SetupReads(Transaction transaction, params Ledger[] ledgers)
    {
        _transactionRepository
            .GetAffectedLedgerIdsAsync(transaction.Id, Arg.Any<CancellationToken>())
            .Returns(ledgers.Select(ledger => ledger.Id).ToArray());

        _transactionRepository
            .GetWithActiveMovementsAsync(transaction.Id, Arg.Any<CancellationToken>())
            .Returns(transaction);

        SetupLedgers(ledgers);
    }

    private void SetupLedgers(params Ledger[] ledgers)
    {
        _ledgerRepository
            .GetManyWithMembersAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ledgers);
    }

    private UpdateLedgerTransactionCommand CreateCommand(Ledger ledger, Transaction transaction)
    {
        return new UpdateLedgerTransactionCommand(
            ledger.Id,
            transaction.Id,
            transaction.Description,
            transaction.Amount,
            transaction.OccurredAt,
            MovementType.Outflow,
            transaction.FindActiveLedgerMovement(ledger.Id)?.CategoryId,
            _actorId);
    }

    private async Task AssertFailedWithoutCommitAsync(Error expected, Result result)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(expected, result.Error);
        await _databaseTransaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await _databaseTransaction.Received(1).DisposeAsync();
    }
}
