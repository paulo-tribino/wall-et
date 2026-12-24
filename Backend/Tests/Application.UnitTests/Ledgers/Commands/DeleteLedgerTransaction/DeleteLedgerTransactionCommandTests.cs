using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Ledgers.Commands.DeleteLedgerTransaction;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SharedKernel;

namespace Application.UnitTests.Ledgers.Commands.DeleteLedgerTransaction;

public sealed class DeleteLedgerTransactionCommandTests
{
    private const string OriginalDescription = TransactionFixture.Description;

    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly ITransactionRepository _transactionRepository = Substitute.For<ITransactionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUnitOfWorkTransaction _databaseTransaction = Substitute.For<IUnitOfWorkTransaction>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();
    private readonly DeleteLedgerTransactionCommandHandler _handler;

    public DeleteLedgerTransactionCommandTests()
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

        _handler = new DeleteLedgerTransactionCommandHandler(
            _userRepository,
            _ledgerRepository,
            _transactionRepository,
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
        TransactionFixture.AddLedgerMovement(transaction, otherLedger, _actorId);
        TransactionFixture.AddGoalMovement(_transactionRepository, transaction, goalLedger, _actorId);
        SetupReads(transaction, ledger, otherLedger, goalLedger);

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

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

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

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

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

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(UserErrors.NotFound, result);
        Assert.Null(transaction.DeletedAt);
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

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(LedgerErrors.NotFound, result);
        Assert.Null(transaction.DeletedAt);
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

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(LedgerErrors.NotFound, result);
        Assert.Null(transaction.DeletedAt);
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

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.NotFound, result);
        Assert.Null(transaction.DeletedAt);
    }

    [Fact]
    public async Task HandleAsync_ReturnsForbidden_WhenMemberDidNotRecordTransaction()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Member);
        var transaction = TransactionFixture.CreateTransaction(ledger, _otherUserId);
        SetupReads(transaction, ledger);

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.Forbidden, result);
        Assert.Null(transaction.DeletedAt);
    }

    [Fact]
    public async Task HandleAsync_DeletesTransaction_WhenMemberRecordedIt()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Member);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        SetupReads(transaction, ledger);

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.Equal(_actorId, transaction.DeletedBy);
    }

    [Fact]
    public async Task HandleAsync_ReturnsForbidden_WhenActorLacksRightsInLedgerOwningGoal()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var goalLedger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Member);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        TransactionFixture.AddGoalMovement(_transactionRepository, transaction, goalLedger, _otherUserId);
        SetupReads(transaction, ledger, goalLedger);

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        await AssertFailedWithoutCommitAsync(TransactionErrors.Forbidden, result);
        Assert.Null(transaction.DeletedAt);
    }

    [Fact]
    public async Task HandleAsync_DeletesEveryMovement_WhenAffectedLedgerIsDeleted()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var deletedLedger = LedgerFixture.CreateLedgerFor(_actorId, null);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        var deletedLedgerMovement = TransactionFixture.AddLedgerMovement(transaction, deletedLedger, _otherUserId);
        SetupReads(transaction, ledger, deletedLedger);
        SetupLedgers(ledger);

        // Act
        var result = await _handler.HandleAsync(CreateCommand(ledger, transaction), cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
        Assert.NotNull(transaction.DeletedAt);
        Assert.NotNull(deletedLedgerMovement.DeletedAt);
    }

    [Fact]
    public async Task HandleAsync_ReturnsTransactionNotFound_WhenDeletionIsRepeated()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = LedgerFixture.CreateLedgerFor(_actorId, LedgerRole.Owner);
        var transaction = TransactionFixture.CreateTransaction(ledger, _actorId);
        var command = CreateCommand(ledger, transaction);
        SetupReads(transaction, ledger);

        // The repository returns only non-deleted transactions.
        _transactionRepository
            .GetWithActiveMovementsAsync(transaction.Id, cancellationToken)
            .Returns(_ => transaction.DeletedAt.HasValue ? null : transaction);

        // Act
        var first = await _handler.HandleAsync(command, cancellationToken);
        var repeated = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(first.IsSuccess);
        Assert.True(repeated.IsFailure);
        Assert.Equal(TransactionErrors.NotFound, repeated.Error);
        await _databaseTransaction.Received(1).CommitAsync(cancellationToken);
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

    private DeleteLedgerTransactionCommand CreateCommand(Ledger ledger, Transaction transaction)
    {
        return new DeleteLedgerTransactionCommand(
            ledger.Id,
            transaction.Id,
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
