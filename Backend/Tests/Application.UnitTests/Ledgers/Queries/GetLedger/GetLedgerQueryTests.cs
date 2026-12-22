using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.UseCases.Ledgers.Queries.GetLedger;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Ledgers.Queries.GetLedger;

public sealed class GetLedgerQueryTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerView _ledgerView = Substitute.For<ILedgerView>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Guid _ledgerId = Guid.NewGuid();
    private readonly GetLedgerQueryHandler _handler;

    public GetLedgerQueryTests()
    {
        _handler = new GetLedgerQueryHandler(_userRepository, _ledgerView);
    }

    [Theory]
    [InlineData(LedgerRole.Owner)]
    [InlineData(LedgerRole.Member)]
    public async Task HandleAsync_ReturnsScopedData_WhenActorIsMember(LedgerRole role)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledger = new LedgerDto(
            _ledgerId,
            "Ledger",
            null,
            "EUR",
            role);

        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(true);

        _ledgerView
            .GetForUserAsync(_ledgerId, _actorId, cancellationToken)
            .Returns(ledger);

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ledger, result.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsLedgerNotFound_WhenLedgerIsNotVisible()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(true);

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.NotFound, result.Error);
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
        Assert.Empty(_ledgerView.ReceivedCalls());
    }
}
