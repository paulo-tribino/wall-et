using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Users.Commands.DeleteUser;
using Domain.Entities.Ledgers;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Users.Commands.DeleteUser;

public sealed class DeleteUserCommandTests
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DeleteUserCommandHandler _handler;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly IUnitOfWorkTransaction _transaction;

    public DeleteUserCommandTests()
    {
        _userRepository = Substitute.For<IUserRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();
        _ledgerRepository = Substitute.For<ILedgerRepository>();
        _transaction = Substitute.For<IUnitOfWorkTransaction>();
        _unitOfWork.BeginLockedTransactionAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>())
            .Returns(_transaction);
        _ledgerRepository.GetActiveLedgerIdsForUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Guid>());
        _ledgerRepository.GetWithMembersForUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Ledger>());

        _handler = new DeleteUserCommandHandler(
            _userRepository,
            _ledgerRepository,
            _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_ReturnsUserNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateValidCommand(Guid.NewGuid());

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
        Assert.Empty(_ledgerRepository.ReceivedCalls());
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task HandleAsync_AppliesDeletionToLedgersReadAfterLocking()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = UserFixture.CreateUser();

        var first = Ledger.Create(
            "First",
            null,
            "EUR",
            user.Id).Value!;

        var second = Ledger.Create(
            "Second",
            null,
            "EUR",
            user.Id).Value!;

        // Discovered before locking, but no longer returned by the read that follows.
        var endedLedgerId = Guid.NewGuid();

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _ledgerRepository
            .GetActiveLedgerIdsForUserAsync(user.Id, cancellationToken)
            .Returns(new[] { first.Id, second.Id, endedLedgerId });

        _ledgerRepository
            .GetWithMembersForUserAsync(user.Id, cancellationToken)
            .Returns(new[] { first, second });

        // Act
        var result = await _handler.HandleAsync(CreateValidCommand(user.Id), cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(first.Members.Single().DeletedAt);
        Assert.NotNull(second.Members.Single().DeletedAt);
        Assert.NotNull(user.DeletedAt);
        await _transaction.Received(1).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_ReturnsDomainError_WithoutCommitting()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = UserFixture.CreateUser();

        // The departing user is not a member, so the ledger rejects the removal.
        var ledger = Ledger.Create(
            "Ledger",
            null,
            "EUR",
            Guid.NewGuid()).Value!;

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _ledgerRepository
            .GetWithMembersForUserAsync(user.Id, cancellationToken)
            .Returns(new[] { ledger });

        // Act
        var result = await _handler.HandleAsync(CreateValidCommand(user.Id), cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerMemberErrors.NotFound, result.Error);
        Assert.Null(user.DeletedAt);
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task HandleAsync_SkipsLedgerLocks_WhenUserHasNoActiveLedgers()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = UserFixture.CreateUser();

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        // Act
        var result = await _handler.HandleAsync(CreateValidCommand(user.Id), cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(user.DeletedAt);
        await _transaction.DidNotReceive().AcquireLocksAsync(cancellationToken, Arg.Any<string[]>());
        await _transaction.Received(1).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_AcquiresUserLockBeforeSortedLedgerLocks()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = UserFixture.CreateUser();
        var ledgerIds = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var expectedLedgerKeys = ledgerIds
            .Select(LedgerLock.GetKey)
            .Order(StringComparer.Ordinal)
            .ToArray();

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _ledgerRepository
            .GetActiveLedgerIdsForUserAsync(user.Id, cancellationToken)
            .Returns(ledgerIds);

        // Act
        var result = await _handler.HandleAsync(CreateValidCommand(user.Id), cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Received.InOrder(() =>
        {
            _unitOfWork.BeginLockedTransactionAsync(
                cancellationToken,
                Arg.Is<string[]>(keys =>
                    keys.SequenceEqual(new[] { UserLock.GetKey(user.Id) })));
            _userRepository.GetByIdAsync(user.Id, cancellationToken);
            _ledgerRepository.GetActiveLedgerIdsForUserAsync(user.Id, cancellationToken);
            _transaction.AcquireLocksAsync(
                cancellationToken,
                Arg.Is<string[]>(keys =>
                    keys.SequenceEqual(expectedLedgerKeys)));
            _ledgerRepository.GetWithMembersForUserAsync(user.Id, cancellationToken);
            _transaction.CommitAsync(cancellationToken);
        });
        await _ledgerRepository.Received(1).GetActiveLedgerIdsForUserAsync(user.Id, cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_RollsBack_WhenLedgerReadFails()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = UserFixture.CreateUser();
        var ledgerIds = new[] { Guid.NewGuid(), Guid.NewGuid() };

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _ledgerRepository
            .GetActiveLedgerIdsForUserAsync(user.Id, cancellationToken)
            .Returns(ledgerIds);

        _ledgerRepository
            .GetWithMembersForUserAsync(user.Id, cancellationToken)
            .ThrowsAsync(new InvalidOperationException());

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.HandleAsync(CreateValidCommand(user.Id), cancellationToken));

        // Assert
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
        Assert.Null(user.DeletedAt);
    }

    private static DeleteUserCommand CreateValidCommand(Guid userId)
    {
        return new DeleteUserCommand(
            userId,
            deletedBy: userId);
    }
}
