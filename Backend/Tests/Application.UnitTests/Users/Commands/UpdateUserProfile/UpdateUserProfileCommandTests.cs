using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Locks;
using Application.UseCases.Users.Commands.UpdateUserProfile;
using Domain.Entities.Users;
using Domain.Errors.Users;
using NSubstitute;

namespace Application.UnitTests.Users.Commands.UpdateUserProfile;

public sealed class UpdateUserProfileCommandHandlerTests
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUnitOfWorkTransaction _transaction;
    private readonly UpdateUserProfileCommandHandler _handler;

    public UpdateUserProfileCommandHandlerTests()
    {
        _userRepository = Substitute.For<IUserRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();
        _transaction = Substitute.For<IUnitOfWorkTransaction>();
        _unitOfWork.BeginLockedTransactionAsync(Arg.Any<CancellationToken>(), Arg.Any<string[]>()).Returns(_transaction);

        _handler = new UpdateUserProfileCommandHandler(
            _userRepository,
            _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenUserNotFound()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        _userRepository
            .GetByIdAsync(Arg.Any<Guid>(), cancellationToken)
            .Returns(Task.FromResult<User?>(null));

        var command = CreateValidCommand(Guid.NewGuid());

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenUsernameAlreadyInUse()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = UserFixture.CreateUser(username: "notjohndoe");

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _userRepository
            .ExistsByUsernameAsync(Arg.Any<string>(), user.Id, cancellationToken)
            .Returns(true);

        var command = CreateValidCommand(user.Id);

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.UsernameAlreadyInUse, result.Error);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenEmailAlreadyInUse()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = UserFixture.CreateUser(email: "notjohndoe@example.com");

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _userRepository
            .ExistsByEmailAsync(Arg.Any<string>(), user.Id, cancellationToken)
            .Returns(true);

        var command = CreateValidCommand(user.Id);

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.EmailAlreadyInUse, result.Error);
    }

    [Fact]
    public async Task HandleAsync_ReturnsSuccess_WhenProfileUpdatedSuccessfully()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var user = UserFixture.CreateUser();

        _userRepository
            .GetByIdAsync(user.Id, cancellationToken)
            .Returns(user);

        _userRepository
            .ExistsByUsernameAsync(Arg.Any<string>(), user.Id, cancellationToken)
            .Returns(false);

        _userRepository
            .ExistsByEmailAsync(Arg.Any<string>(), user.Id, cancellationToken)
            .Returns(false);

        var command = CreateValidCommand(user.Id);

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(command.name, user.Name);
        Assert.Equal(command.username, user.Username);
        Assert.Equal(command.email, user.Email);

        await _userRepository.Received(1).ExistsByUsernameAsync(command.username, user.Id, cancellationToken);
        await _userRepository.Received(1).ExistsByEmailAsync(command.email, user.Id, cancellationToken);
        await _unitOfWork.Received(1).BeginLockedTransactionAsync(
            cancellationToken,
            Arg.Is<string[]>(keys => keys.SequenceEqual(new[] { UserLock.GetKey(user.Id) })));
        await _transaction.Received(1).CommitAsync(cancellationToken);
    }

    private static UpdateUserProfileCommand CreateValidCommand(Guid userId)
    {
        return new UpdateUserProfileCommand(
            userId: userId,
            name: "John Doe",
            username: "johndoe",
            email: "johndoe@example.com",
            updatedBy: null);
    }
}
