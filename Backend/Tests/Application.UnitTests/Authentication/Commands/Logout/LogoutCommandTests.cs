using Application.Abstractions.Authentication;
using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.UseCases.Authentication.Commands.Logout;
using NSubstitute;

namespace Application.UnitTests.Authentication.Commands.Logout;

public sealed class LogoutCommandHandlerTests
{
    private readonly IRefreshTokenProvider _tokenProvider;
    private readonly IRefreshTokenRepository _tokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUnitOfWorkTransaction _transaction;
    private readonly LogoutCommandHandler _handler;

    public LogoutCommandHandlerTests()
    {
        _tokenProvider = Substitute.For<IRefreshTokenProvider>();
        _tokenRepository = Substitute.For<IRefreshTokenRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();
        _transaction = Substitute.For<IUnitOfWorkTransaction>();
        _handler = new LogoutCommandHandler(_tokenProvider, _tokenRepository, _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_UnknownTokenReturnsSuccessWithoutStartingTransaction()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        _tokenProvider
            .Hash("unknown-token")
            .Returns("unknown-hash");

        _tokenRepository
            .GetFamilyIdByHashAsync("unknown-hash", cancellationToken)
            .Returns(Task.FromResult<Guid?>(null));

        // Act
        var result = await _handler.HandleAsync(
            new LogoutCommand("unknown-token"),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);

        await _unitOfWork.DidNotReceive()
            .BeginLockedTransactionAsync(
                Arg.Any<CancellationToken>(),
                Arg.Any<string[]>());

        await _tokenRepository.DidNotReceive()
            .RevokeFamilyAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_RecognizedTokenLocksAndRevokesItsFamily()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var familyId = Guid.NewGuid();

        _tokenProvider
            .Hash("recognized-token")
            .Returns("recognized-hash");

        _tokenRepository
            .GetFamilyIdByHashAsync("recognized-hash", cancellationToken)
            .Returns(familyId);

        _unitOfWork
            .BeginLockedTransactionAsync(cancellationToken, Arg.Any<string[]>())
            .Returns(_transaction);

        // Act
        var result = await _handler.HandleAsync(
            new LogoutCommand("recognized-token"),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);

        await _unitOfWork.Received(1).BeginLockedTransactionAsync(
            cancellationToken,
            Arg.Is<string[]>(keys =>
                keys.SequenceEqual(new[] { $"refresh-family:{familyId:N}" })));

        await _tokenRepository.Received(1).RevokeFamilyAsync(
            familyId,
            Arg.Any<DateTime>(),
            cancellationToken);

        await _transaction.Received(1).CommitAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_CommitFailurePropagatesInsteadOfReturningSuccess()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var familyId = Guid.NewGuid();

        _tokenProvider
            .Hash("recognized-token")
            .Returns("recognized-hash");

        _tokenRepository
            .GetFamilyIdByHashAsync("recognized-hash", cancellationToken)
            .Returns(familyId);

        _unitOfWork
            .BeginLockedTransactionAsync(cancellationToken, Arg.Any<string[]>())
            .Returns(_transaction);

        _transaction
            .CommitAsync(cancellationToken)
            .Returns<Task>(_ => throw new InvalidOperationException("Commit failed"));

        // Act / Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.HandleAsync(new LogoutCommand("recognized-token"), cancellationToken));
    }
}
