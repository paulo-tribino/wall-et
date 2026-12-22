using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Application.UseCases.Ledgers.Queries.GetLedgers;
using Domain.Enums;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Ledgers.Queries.GetLedgers;

public sealed class GetLedgersQueryTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerView _ledgerView = Substitute.For<ILedgerView>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Guid _ledgerId = Guid.NewGuid();
    private readonly GetLedgersQueryHandler _handler;

    public GetLedgersQueryTests()
    {
        _handler = new GetLedgersQueryHandler(_userRepository, _ledgerView);
    }

    [Theory]
    [InlineData(LedgerRole.Owner)]
    [InlineData(LedgerRole.Member)]
    public async Task HandleAsync_ReturnsScopedData_WhenActorIsMember(LedgerRole role)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var ledgers = new CursorPage<LedgerDto>(
            [
                new(
                    _ledgerId,
                    "Ledger",
                    null,
                    "EUR", role)
            ],
            CursorPaging.DefaultPageSize,
            null);

        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(true);

        _ledgerView
            .GetPageForUserAsync(
                _actorId,
                CursorPaging.DefaultPageSize,
                null,
                cancellationToken)
            .Returns(ledgers);

        // Act
        var result = await _handler.HandleAsync(new(_actorId), cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ledgers, result.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsUserNotFound_WhenActorIsNotActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var result = await _handler.HandleAsync(new(_actorId), cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
        Assert.Empty(_ledgerView.ReceivedCalls());
    }
}
