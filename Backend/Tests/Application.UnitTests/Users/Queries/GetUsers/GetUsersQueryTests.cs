using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Application.UseCases.Users.Queries.GetUsers;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandlerTests
{
    private readonly IUserRepository _userRepository;
    private readonly IUserView _userView;
    private readonly GetUsersQueryHandler _handler;

    public GetUsersQueryHandlerTests()
    {
        _userRepository = Substitute.For<IUserRepository>();
        _userView = Substitute.For<IUserView>();

        _handler = new GetUsersQueryHandler(_userRepository, _userView);
    }

    [Fact]
    public async Task HandleAsync_ReturnsPage_WhenActorIsActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        var cursor = Guid.NewGuid();
        var page = new CursorPage<UserDto>(
            [
                UserFixture.CreateUserDto(Guid.NewGuid())
            ],
            10,
            null);

        _userRepository
            .ExistsByIdAsync(actorId, cancellationToken)
            .Returns(true);

        _userView
            .GetPageAsync(10, cursor, cancellationToken)
            .Returns(page);

        // Act
        var result = await _handler.HandleAsync(
            new GetUsersQuery(
                actorId,
                10,
                cursor),
            cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(page, result.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenActorIsNotActive()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var result = await _handler.HandleAsync(
            new GetUsersQuery(Guid.NewGuid()),
            cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.InactiveActor, result.Error);
        await _userView.DidNotReceiveWithAnyArgs()
            .GetPageAsync(
                default,
                default,
                TestContext.Current.CancellationToken);
    }
}
