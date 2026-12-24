using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Application.UseCases.Ledgers.Queries.GetLedgerMembers;
using Domain.Enums;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Ledgers.Queries.GetLedgerMembers;

public sealed class GetLedgerMembersQueryTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILedgerRepository _ledgerRepository = Substitute.For<ILedgerRepository>();
    private readonly ILedgerView _ledgerView = Substitute.For<ILedgerView>();
    private readonly Guid _actorId = Guid.NewGuid();
    private readonly Guid _ledgerId = Guid.NewGuid();
    private readonly GetLedgerMembersQueryHandler _handler;

    public GetLedgerMembersQueryTests()
    {
        _handler = new GetLedgerMembersQueryHandler(
            _userRepository,
            _ledgerRepository,
            _ledgerView);
    }

    [Theory]
    [InlineData(LedgerRole.Owner)]
    [InlineData(LedgerRole.Member)]
    public async Task HandleAsync_ReturnsScopedData_WhenActorIsMember(LedgerRole role)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var members = new CursorPage<LedgerMemberDto>(
            [
                new(
                    Guid.NewGuid(),
                    _actorId,
                    role,
                    DateTime.UtcNow)
            ],
            CursorPaging.DefaultPageSize,
            null);

        _userRepository
            .ExistsByIdAsync(_actorId, cancellationToken)
            .Returns(true);

        _ledgerRepository
            .ExistsForUserAsync(_ledgerId, _actorId, cancellationToken)
            .Returns(true);

        _ledgerView
            .GetMembersPageForUserAsync(
                _ledgerId,
                _actorId,
                CursorPaging.DefaultPageSize,
                null,
                cancellationToken)
            .Returns(members);

        // Act
        var result = await _handler.HandleAsync(
            new(_ledgerId, _actorId),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(members, result.Value);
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
        await _ledgerView
            .DidNotReceiveWithAnyArgs()
            .GetMembersPageForUserAsync(
                default,
                default,
                default,
                default,
                TestContext.Current.CancellationToken);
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
        Assert.Empty(_ledgerView.ReceivedCalls());
    }
}
