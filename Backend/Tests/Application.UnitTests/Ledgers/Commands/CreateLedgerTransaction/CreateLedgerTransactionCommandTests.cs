using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Ledgers.Commands.CreateLedgerTransaction;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using Domain.Errors.Categories;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using NSubstitute;
using SharedKernel;

namespace Application.UnitTests.Ledgers.Commands.CreateLedgerTransaction;

public sealed class CreateLedgerTransactionCommandTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly ITransactionRepository _transactionRepository = Substitute.For<ITransactionRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IUnitOfWorkTransaction _transaction = Substitute.For<IUnitOfWorkTransaction>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Ledger _ledger;
    private readonly CreateLedgerTransactionCommandHandler _handler;

    public CreateLedgerTransactionCommandTests()
    {
        _ledger = LedgerFixture.CreateLedger(_actorId);

        _unitOfWork
            .BeginLockedTransactionAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>())
            .Returns(_transaction);

        _userRepository
            .ExistsByIdAsync(_actorId, Arg.Any<CancellationToken>())
            .Returns(true);

        _ledgerRepository
            .GetWithMembersAsync(_ledger.Id, Arg.Any<CancellationToken>())
            .Returns(_ledger);

        _handler = new CreateLedgerTransactionCommandHandler(
            _userRepository,
            _ledgerRepository,
            _categoryRepository,
            _transactionRepository,
            _unitOfWork);
    }

    [Theory]
    [InlineData(MovementType.Inflow)]
    [InlineData(MovementType.Outflow)]
    public async Task HandleAsync_CreatesTransactionAndMovement_WhenActorAndValuesAreValid(MovementType type)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateCommand() with { Type = type };

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);

        await _transactionRepository.Received(1).AddAsync(
            Arg.Is<Transaction>(transaction =>
                transaction.Id == result.Value &&
                transaction.CreatedBy == _actorId &&
                transaction.LedgerMovements.Count == 1 &&
                transaction.LedgerMovements.Single().LedgerId == _ledger.Id &&
                transaction.LedgerMovements.Single().Type == type &&
                transaction.LedgerMovements.Single().CategoryId == null &&
                transaction.LedgerMovements.Single().CreatedBy == _actorId),
            cancellationToken);

        await _categoryRepository
            .DidNotReceiveWithAnyArgs()
            .IsAvailableForLedgerAsync(
                default,
                default,
                TestContext.Current.CancellationToken);

        await _transaction.Received(1).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_LocksChecksAndCommits_InOrder()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var categoryId = Guid.NewGuid();
        var command = CreateCommand() with { CategoryId = categoryId };

        _categoryRepository
            .IsAvailableForLedgerAsync(
                categoryId,
                _ledger.Id,
                cancellationToken)
            .Returns(true);

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);

        Received.InOrder(() =>
        {
            _unitOfWork.BeginLockedTransactionAsync(
                cancellationToken,
                Arg.Is<string[]>(keys => keys.SequenceEqual(new[]
                {
                    UserLock.GetKey(_actorId), LedgerLock.GetKey(_ledger.Id)
                })));
            _userRepository.ExistsByIdAsync(_actorId, cancellationToken);
            _ledgerRepository.GetWithMembersAsync(_ledger.Id, cancellationToken);
            _categoryRepository.IsAvailableForLedgerAsync(
                categoryId,
                _ledger.Id,
                cancellationToken);
            _transactionRepository.AddAsync(
                Arg.Is<Transaction>(transaction =>
                    transaction.LedgerMovements.Single().CategoryId == categoryId),
                cancellationToken);
            _transaction.CommitAsync(cancellationToken);
            _transaction.DisposeAsync();
        });
    }

    [Fact]
    public async Task HandleAsync_ReturnsUserNotFound_WhenActorIsNotActive()
    {
        // Arrange
        _userRepository
            .ExistsByIdAsync(_actorId, Arg.Any<CancellationToken>())
            .Returns(false);

        // Act & Assert
        await AssertRejectedAsync(CreateCommand(), UserErrors.NotFound);
    }

    [Fact]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenLedgerIsMissing()
    {
        // Arrange
        var command = CreateCommand() with { LedgerId = Guid.NewGuid() };

        // Act & Assert
        await AssertRejectedAsync(command, LedgerErrors.NotFound);
    }

    [Fact]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenActorIsNotMember()
    {
        // Arrange
        var ledger = LedgerFixture.CreateLedger(Guid.NewGuid());

        _ledgerRepository
            .GetWithMembersAsync(ledger.Id, Arg.Any<CancellationToken>())
            .Returns(ledger);

        var command = CreateCommand() with { LedgerId = ledger.Id };

        // Act & Assert
        await AssertRejectedAsync(command, LedgerErrors.NotFound);
    }

    [Fact]
    public async Task HandleAsync_ReturnsCategoryNotAvailable_WhenCategoryIsIneligible()
    {
        // Arrange
        var command = CreateCommand() with { CategoryId = Guid.NewGuid() };

        // Act & Assert
        await AssertRejectedAsync(command, CategoryErrors.NotAvailable);
    }

    [Fact]
    public async Task HandleAsync_RejectsInexactAmount_WithoutWriting()
    {
        // Arrange
        var command = CreateCommand() with { Amount = 0.00001m };

        // Act & Assert
        await AssertRejectedAsync(command, TransactionErrors.InexactAmount);
    }

    [Fact]
    public async Task HandleAsync_RejectsUnsupportedType_WithoutWriting()
    {
        // Arrange
        var command = CreateCommand() with { Type = (MovementType)99 };

        // Act & Assert
        await AssertRejectedAsync(command, LedgerMovementErrors.InvalidType);
    }

    private async Task AssertRejectedAsync(CreateLedgerTransactionCommand command, Error error)
    {
        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);

        await _transactionRepository
            .DidNotReceiveWithAnyArgs()
            .AddAsync(default!, TestContext.Current.CancellationToken);
        await _transaction.DidNotReceiveWithAnyArgs().CommitAsync(TestContext.Current.CancellationToken);
        await _transaction.Received(1).DisposeAsync();
    }

    private CreateLedgerTransactionCommand CreateCommand()
    {
        return new CreateLedgerTransactionCommand(
            _ledger.Id,
            "Groceries",
            12.5m,
            DateTime.UtcNow,
            MovementType.Outflow,
            null,
            _actorId);
    }
}
