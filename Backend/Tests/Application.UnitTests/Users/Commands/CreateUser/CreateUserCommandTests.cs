using System.Data.Common;
using Application.Abstractions.Database;
using Application.Abstractions.Hashers;
using Application.Abstractions.Repositories;
using Application.UseCases.Users.Commands.CreateUser;
using Domain.Entities.Users;
using Domain.Errors.Users;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Users.Commands.CreateUser;

public sealed class CreateUserCommandHandlerTests
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CreateUserCommandHandler _handler;

    public CreateUserCommandHandlerTests()
    {
        _userRepository = Substitute.For<IUserRepository>();
        _passwordHasher = Substitute.For<IPasswordHasher>();
        _unitOfWork = Substitute.For<IUnitOfWork>();

        _handler = new CreateUserCommandHandler(
            _userRepository,
            _passwordHasher,
            _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_ReturnsSuccess_WhenUserIsCreatedSuccessfully()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        _passwordHasher
            .Hash(Arg.Any<string>())
            .Returns("hashed_password");

        var command = CreateValidCommand();

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value);

        await _userRepository.Received(1).AddAsync(Arg.Any<User>(), cancellationToken);
        await _unitOfWork.Received(1).SaveChangesAsync(cancellationToken);
        await _unitOfWork.DidNotReceive().BeginLockedTransactionAsync(cancellationToken, Arg.Any<string[]>());
        await _userRepository.Received(1).ExistsByUsernameAsync(command.username, cancellationToken);
        await _userRepository.Received(1).ExistsByEmailAsync(command.email, cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenUsernameAlreadyExists()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateValidCommand();

        _userRepository
            .ExistsByUsernameAsync(command.username, cancellationToken)
            .Returns(true);

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.UsernameAlreadyInUse, result.Error);
        await _userRepository.DidNotReceive().AddAsync(Arg.Any<User>(), cancellationToken);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_ReturnsError_WhenEmailAlreadyExists()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateValidCommand();

        _userRepository
            .ExistsByEmailAsync(command.email, cancellationToken)
            .Returns(true);

        // Act
        var result = await _handler.HandleAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(UserErrors.EmailAlreadyInUse, result.Error);
        await _userRepository.DidNotReceive().AddAsync(Arg.Any<User>(), cancellationToken);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(cancellationToken);
    }

    [Fact]
    public async Task HandleAsync_PropagatesUniqueViolation_ForSenderToMap()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = CreateValidCommand();
        var exception = new DbUpdateException("Unique violation", new UniqueViolationException());

        _unitOfWork
            .SaveChangesAsync(cancellationToken)
            .ThrowsAsync(exception);

        // Act
        var thrown = await Assert.ThrowsAsync<DbUpdateException>(() =>
            _handler.HandleAsync(command, cancellationToken));

        // Assert
        Assert.Same(exception, thrown);
    }

    private static CreateUserCommand CreateValidCommand()
    {
        return new CreateUserCommand(
            name: "John Doe",
            username: "johndoe",
            email: "johndoe@example.com",
            password: "Password123",
            createdBy: null);
    }

    private sealed class UniqueViolationException : DbException
    {
        public override string SqlState => "23505";
    }
}
