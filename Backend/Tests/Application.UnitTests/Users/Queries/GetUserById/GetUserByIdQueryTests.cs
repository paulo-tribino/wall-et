using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.UseCases.Users.Queries.GetUserById;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Users.Queries.GetUserById;

public sealed class GetUserByIdQueryHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private readonly IUserRepository _userRepository;
    private readonly IUserView _userView;
    private readonly GetUserByIdQueryHandler _handler;

    public GetUserByIdQueryHandlerTests()
    {
        _userView = Substitute.For<IUserView>();

        _userRepository = Substitute.For<IUserRepository>();
        _userRepository
            .ExistsByIdAsync(ActorId, Arg.Any<CancellationToken>())
            .Returns(true);

        _handler = new GetUserByIdQueryHandler(_userRepository, _userView);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenUserNotFound()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        _userView
            .GetByIdAsync(Arg.Any<Guid>(), cancellationToken)
            .Returns(Task.FromResult<UserDto?>(null));

        var query = CreateValidQuery(Guid.NewGuid());

        // Act
        var result = await _handler.HandleAsync(query, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task HandleAsync_ReturnsSuccess_WhenUserFound()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var userId = Guid.NewGuid();
        var userDto = UserFixture.CreateUserDto(userId);

        _userView
            .GetByIdAsync(userId, cancellationToken)
            .Returns(userDto);

        var query = CreateValidQuery(userId);

        // Act
        var result = await _handler.HandleAsync(query, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(userDto, result.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenActorIsNotActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var query = new GetUserByIdQuery(Guid.NewGuid(), Guid.NewGuid());

        // Act
        var result = await _handler.HandleAsync(query, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InactiveActor, result.Error);
        await _userView.DidNotReceiveWithAnyArgs().GetByIdAsync(default, TestContext.Current.CancellationToken);
    }

    private static GetUserByIdQuery CreateValidQuery(Guid userId)
    {
        return new GetUserByIdQuery(userId, ActorId);
    }
}
