using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Application.Errors;
using Application.UseCases.Ledgers.Queries.GetLedgerTransactions;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Ledgers.Queries.GetLedgerTransactions;

public sealed class GetLedgerTransactionsQueryTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly ILedgerTransactionView _ledgerTransactionView = Substitute.For<ILedgerTransactionView>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Guid _ledgerId = Guid.NewGuid();
    private readonly GetLedgerTransactionsQueryHandler _handler;

    public GetLedgerTransactionsQueryTests()
    {
        _handler = new GetLedgerTransactionsQueryHandler(
            _userRepository,
            _ledgerRepository,
            _ledgerTransactionView);
    }

    [Fact]
    public async Task HandleAsync_ReturnsScopedData_WhenActorIsMember()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var page = CreatePage();

        ArrangeActiveActor();
        ArrangeVisibleLedger();

        _ledgerTransactionView
            .GetPageForUserAsync(
                _ledgerId,
                _actorId,
                CursorPaging.DefaultPageSize,
                null,
                cancellationToken)
            .Returns(page);

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(page, result.Value);
    }

    [Fact]
    public async Task HandleAsync_PassesCursor_WhenCursorIsProvided()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var cursor = Guid.NewGuid();
        var page = CreatePage();

        ArrangeActiveActor();
        ArrangeVisibleLedger();

        _ledgerTransactionView
            .GetPageForUserAsync(
                _ledgerId,
                _actorId,
                5,
                cursor,
                cancellationToken)
            .Returns(page);

        // Act
        var result = await _handler.HandleAsync(
            new(
                _ledgerId,
                _actorId,
                5,
                cursor),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(page, result.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsInvalidCursor_WhenCursorIsNotInLedger()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        ArrangeActiveActor();
        ArrangeVisibleLedger();

        var cursor = Guid.NewGuid();
        _ledgerTransactionView
            .GetPageForUserAsync(
                _ledgerId,
                _actorId,
                CursorPaging.DefaultPageSize,
                cursor,
                cancellationToken)
            .Returns((CursorPage<LedgerTransactionDto>?)null);

        // Act
        var result = await _handler.HandleAsync(
            new(
                _ledgerId,
                _actorId,
                CursorPaging.DefaultPageSize,
                cursor),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(ValidationErrors.InvalidCursor, result.Error);
    }

    [Fact]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenLedgerIsNotVisible()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        ArrangeActiveActor();

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _actorId),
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
            new(_ledgerId, _actorId),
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

    private static CursorPage<LedgerTransactionDto> CreatePage()
    {
        return new CursorPage<LedgerTransactionDto>(
            [],
            CursorPaging.DefaultPageSize,
            null);
    }
}
