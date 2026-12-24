using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.UseCases.Ledgers.Queries.GetLedgerTransaction;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Ledgers.Queries.GetLedgerTransaction;

public sealed class GetLedgerTransactionQueryTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly ILedgerTransactionView _ledgerTransactionView = Substitute.For<ILedgerTransactionView>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Guid _ledgerId = Guid.NewGuid();
    private readonly Guid _transactionId = Guid.NewGuid();
    private readonly GetLedgerTransactionQueryHandler _handler;

    public GetLedgerTransactionQueryTests()
    {
        _handler = new GetLedgerTransactionQueryHandler(
            _userRepository,
            _ledgerRepository,
            _ledgerTransactionView);
    }

    [Fact]
    public async Task HandleAsync_ReturnsScopedData_WhenActorIsMember()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledgerTransaction = new LedgerTransactionDto(
            _transactionId,
            "Groceries",
            12.5m,
            DateTime.UtcNow,
            MovementType.Outflow,
            null,
            _actorId);

        ArrangeActiveActor();
        ArrangeVisibleLedger();

        _ledgerTransactionView
            .GetForUserAsync(
                _ledgerId,
                _transactionId,
                _actorId,
                cancellationToken)
            .Returns(ledgerTransaction);

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _transactionId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ledgerTransaction, result.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsTransactionNotFound_WhenTransactionIsNotInLedger()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        ArrangeActiveActor();
        ArrangeVisibleLedger();

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _transactionId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenLedgerIsNotVisible()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        ArrangeActiveActor();

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _transactionId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, result.Error);
        Assert.Empty(_ledgerTransactionView.ReceivedCalls());
    }

    [Fact]
    public async Task HandleAsync_ReturnsUserNotFound_WhenActorIsNotActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _transactionId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
        Assert.Empty(_ledgerRepository.ReceivedCalls());
        Assert.Empty(_ledgerTransactionView.ReceivedCalls());
    }

    private void ArrangeActiveActor()
    {
        _userRepository
            .ExistsByIdAsync(_actorId, TestContext.Current.CancellationToken)
            .Returns(true);
    }

    private void ArrangeVisibleLedger()
    {
        _ledgerRepository
            .ExistsForUserAsync(_ledgerId, _actorId, TestContext.Current.CancellationToken)
            .Returns(true);
    }
}
