using Application.Abstractions.Authentication;
using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Authentication.Commands.Refresh;
using Domain.Entities.Authentication;
using Domain.Entities.Users;
using NSubstitute;

namespace Application.UnitTests.Authentication.Commands.Refresh;

public sealed class RefreshCommandHandlerTests
{
    private readonly IRefreshTokenProvider _refreshTokenProvider;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtProvider _jwtProvider;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWorkTransaction _transaction;
    private readonly RefreshCommandHandler _handler;

    public RefreshCommandHandlerTests()
    {
        _refreshTokenProvider = Substitute.For<IRefreshTokenProvider>();
        _refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();
        _jwtProvider = Substitute.For<IJwtProvider>();
        _userRepository = Substitute.For<IUserRepository>();
        _transaction = Substitute.For<IUnitOfWorkTransaction>();
        _handler = new RefreshCommandHandler(
            _refreshTokenRepository,
            _refreshTokenProvider,
            _unitOfWork,
            _jwtProvider,
            _userRepository);
    }

    [Fact]
    public async Task HandleAsync_UnknownTokenReturnsFailureWithoutStartingTransaction()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        _refreshTokenProvider
            .Hash("unknown-token")
            .Returns("unknown-hash");

        _refreshTokenRepository
            .GetFamilyIdByHashAsync("unknown-hash", cancellationToken)
            .Returns(Task.FromResult<Guid?>(null));

        // Act
        var result = await _handler.HandleAsync(
            new RefreshCommand("unknown-token"),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);

        await _unitOfWork.DidNotReceive()
            .BeginLockedTransactionAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>());
    }

    [Fact]
    public async Task HandleAsync_UsesFamilyLockAndContinuesToRotateValidToken()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var familyId = Guid.NewGuid();

        var user = User.Create(
            "Test User",
            "test-user",
            "test@example.com",
            "password-hash",
            null);

        var token = RefreshToken.Create(
            user.Id,
            familyId,
            "current-hash",
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(1));

        _refreshTokenProvider
            .Hash("current-token")
            .Returns("current-hash");

        _refreshTokenProvider
            .Generate()
            .Returns("replacement-token");

        _refreshTokenProvider
            .Hash("replacement-token")
            .Returns("replacement-hash");

        _refreshTokenProvider
            .GetExpiresAt(Arg.Any<DateTime>())
            .Returns(DateTime.UtcNow.AddDays(1));

        _refreshTokenRepository
            .GetFamilyIdByHashAsync("current-hash", cancellationToken)
            .Returns(familyId);

        _refreshTokenRepository
            .GetByHashAsync("current-hash", cancellationToken)
            .Returns(token);

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _unitOfWork
            .BeginLockedTransactionAsync(cancellationToken, Arg.Any<string[]>())
            .Returns(_transaction);

        _jwtProvider
            .Generate(user)
            .Returns("access-token");

        _jwtProvider.ExpiresInSeconds.Returns(300);

        // Act
        var result = await _handler.HandleAsync(
            new RefreshCommand("current-token"),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("replacement-token", result.Value!.RefreshToken);

        await _unitOfWork.Received(1).BeginLockedTransactionAsync(
            cancellationToken,
            Arg.Is<string[]>(keys =>
                keys.SequenceEqual(new[] { $"refresh-family:{familyId:N}" })));

        await _transaction.Received(1).CommitAsync(cancellationToken);
        await _refreshTokenRepository.Received(1).AddAsync(
            Arg.Is<RefreshToken>(replacement => replacement.TokenHash == "replacement-hash"),
            cancellationToken);
    }

    [Fact]
    public void FamilyLockKey_PreservesExistingFormat()
    {
        var familyId = Guid.Parse("00112233-4455-6677-8899-aabbccddeeff");

        Assert.Equal("refresh-family:00112233445566778899aabbccddeeff", RefreshTokenFamilyLock.GetKey(familyId));
    }
}
