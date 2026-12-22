using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Ledgers.Commands.ChangeLedgerMemberRole;
using Domain.Entities.Ledgers;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using NSubstitute;
using SharedKernel;

namespace Application.UnitTests.Ledgers.Commands.ChangeLedgerMemberRole;

public sealed class ChangeLedgerMemberRoleCommandTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUnitOfWorkTransaction _transaction = Substitute.For<IUnitOfWorkTransaction>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly ChangeLedgerMemberRoleCommandHandler _handler;

    public ChangeLedgerMemberRoleCommandTests()
    {
        _unitOfWork
            .BeginLockedTransactionAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>())
            .Returns(_transaction);

        _handler = new ChangeLedgerMemberRoleCommandHandler(
            _userRepository,
            _ledgerRepository,
            _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_LocksChecksAndCommits_InOrder()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = Ledger.Create(
            "Ledger",
            null,
            "EUR",
            _actorId).Value!;

        var member = ledger.AddMember(
            Guid.NewGuid(),
            LedgerRole.Member,
            _actorId).Value!;

        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(true);

        _ledgerRepository
            .GetWithMembersAsync(ledger.Id, cancellationToken)
            .Returns(ledger);

        // Act
        var result = await HandleAsync(
            ledger.Id,
            member.Id,
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(LedgerRole.Owner, member.Role);

        Received.InOrder(() =>
        {
            _unitOfWork.BeginLockedTransactionAsync(
                cancellationToken,
                Arg.Is<string[]>(keys => keys.SequenceEqual(new[]
                {
                    UserLock.GetKey(_actorId), LedgerLock.GetKey(ledger.Id)
                })));
            _userRepository.ExistsByIdAsync(_actorId, cancellationToken);
            _ledgerRepository.GetWithMembersAsync(ledger.Id, cancellationToken);
            _transaction.CommitAsync(cancellationToken);
            _transaction.DisposeAsync();
        });
        await _transaction.Received(1).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_ReturnsUserNotFound_WhenActorIsNotActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var result = await HandleAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);

        await _ledgerRepository
            .DidNotReceiveWithAnyArgs()
            .GetWithMembersAsync(default, TestContext.Current.CancellationToken);
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenLedgerIsMissing()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken).Returns(true);

        // Act
        var result = await HandleAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, result.Error);
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task HandleAsync_ReturnsDomainError_WithoutCommitting()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var ledger = Ledger.Create(
            "Ledger",
            null,
            "EUR",
            ownerId).Value!;

        ledger.AddMember(
            _actorId,
            LedgerRole.Member,
            ownerId);

        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(true);

        _ledgerRepository
            .GetWithMembersAsync(ledger.Id, cancellationToken)
            .Returns(ledger);

        // Act
        var result = await HandleAsync(
            ledger.Id,
            Guid.NewGuid(),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.Forbidden, result.Error);
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    private Task<Result> HandleAsync(
        Guid ledgerId,
        Guid memberId,
        CancellationToken cancellationToken)
    {
        return _handler.HandleAsync(new(
                ledgerId,
                memberId,
                LedgerRole.Owner,
                _actorId),
            cancellationToken);
    }
}
