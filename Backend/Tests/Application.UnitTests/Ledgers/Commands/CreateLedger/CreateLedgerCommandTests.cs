using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Ledgers.Commands.CreateLedger;
using Domain.Entities.Ledgers;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Ledgers.Commands.CreateLedger;

public sealed class CreateLedgerCommandTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUnitOfWorkTransaction _transaction = Substitute.For<IUnitOfWorkTransaction>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly CreateLedgerCommandHandler _handler;

    public CreateLedgerCommandTests()
    {
        _unitOfWork
            .BeginLockedTransactionAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>())
            .Returns(_transaction);

        _userRepository
            .ExistsByIdAsync(_actorId, Arg.Any<CancellationToken>())
            .Returns(true);

        _handler = new CreateLedgerCommandHandler(
            _userRepository,
            _ledgerRepository,
            _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_CreatesLedgerAndOwner_WhenActorAndValuesAreValid()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateCommand();

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);

        await _userRepository.Received(1).ExistsByIdAsync(_actorId, cancellationToken);
        await _unitOfWork.Received(1).BeginLockedTransactionAsync(
            cancellationToken,
            Arg.Is<string[]>(keys =>
                keys.SequenceEqual(new[] { UserLock.GetKey(_actorId) })));

        await _ledgerRepository.Received(1).AddAsync(Arg.Is<Ledger>(ledger =>
                ledger.Id == result.Value &&
                ledger.Members.Count == 1 &&
                ledger.Members.Single().LedgerId == result.Value &&
                ledger.Members.Single().UserId == _actorId &&
                ledger.Members.Single().Role == LedgerRole.Owner),
            cancellationToken);

        await _transaction.Received(1).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_RejectsActor_WhenUserIsNotActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateCommand();

        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(false);

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
        await _ledgerRepository.DidNotReceive().AddAsync(Arg.Any<Ledger>(), cancellationToken);
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task HandleAsync_RejectsInvalidLedger_WithoutWriting()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateCommand(name: " ");

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidName, result.Error);
        await _ledgerRepository.DidNotReceive().AddAsync(Arg.Any<Ledger>(), cancellationToken);
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task HandleAsync_RollsBack_WhenWriteFails()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateCommand();

        _ledgerRepository
            .AddAsync(Arg.Any<Ledger>(), cancellationToken)
            .ThrowsAsync(new InvalidOperationException());

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.HandleAsync(command, cancellationToken));

        // Assert
        await _transaction.DidNotReceive().CommitAsync(cancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    private CreateLedgerCommand CreateCommand(string name = "Ledger")
    {
        return new CreateLedgerCommand(
            name,
            null,
            "EUR",
            _actorId);
    }
}
