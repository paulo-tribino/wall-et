using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SharedKernel;

namespace Application.UnitTests.Messaging;

public sealed class ConstraintErrorSenderDecoratorTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly IConstraintErrorMapper _mapper = Substitute.For<IConstraintErrorMapper>();
    private readonly ConstraintErrorSenderDecorator _decorator;

    public ConstraintErrorSenderDecoratorTests()
    {
        _decorator = new ConstraintErrorSenderDecorator(_sender, [_mapper]);
    }

    [Fact]
    public async Task SendAsync_ReturnsMappedFailure_WhenCommandWithResponseConflicts()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new CreateCommand();
        var exception = new DbUpdateException();
        var error = new Error("Test.Conflict");

        _sender
            .SendAsync(command, cancellationToken)
            .ThrowsAsync(exception);

        _mapper.Map(exception).Returns(error);

        // Act
        var result = await _decorator.SendAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public async Task SendAsync_ReturnsMappedFailure_WhenCommandConflicts()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new UpdateCommand();
        var exception = new DbUpdateException();
        var error = new Error("Test.Conflict");

        _sender
            .SendAsync(command, cancellationToken)
            .ThrowsAsync(exception);

        _mapper.Map(exception).Returns(error);

        // Act
        var result = await _decorator.SendAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public async Task SendAsync_UsesFirstMatchingMapper_WhenMultipleMappersAreRegistered()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new UpdateCommand();
        var exception = new DbUpdateException();
        var error = new Error("Test.ConstraintConflict");
        var matchingMapper = Substitute.For<IConstraintErrorMapper>();
        var laterMapper = Substitute.For<IConstraintErrorMapper>();
        var decorator = new ConstraintErrorSenderDecorator(
            _sender,
            [_mapper, matchingMapper, laterMapper]);

        _sender
            .SendAsync(command, cancellationToken)
            .ThrowsAsync(exception);

        matchingMapper.Map(exception).Returns(error);

        // Act
        var result = await decorator.SendAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        _mapper.Received(1).Map(exception);
        matchingMapper.Received(1).Map(exception);
        laterMapper.DidNotReceiveWithAnyArgs().Map(default!);
    }

    [Fact]
    public async Task SendAsync_PropagatesException_WhenConflictIsNotMapped()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new CreateCommand();
        var exception = new DbUpdateException();
        _sender
            .SendAsync(command, cancellationToken)
            .ThrowsAsync(exception);

        // Act
        var thrown = await Assert.ThrowsAsync<DbUpdateException>(() =>
            _decorator.SendAsync(command, cancellationToken));

        // Assert
        Assert.Same(exception, thrown);
    }

    [Fact]
    public async Task SendAsync_PropagatesException_WhenCommandConflictIsNotMapped()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new UpdateCommand();
        var exception = new DbUpdateException();

        _sender
            .SendAsync(command, cancellationToken)
            .ThrowsAsync(exception);

        // Act
        var thrown = await Assert.ThrowsAsync<DbUpdateException>(() =>
            _decorator.SendAsync(command, cancellationToken));

        // Assert
        Assert.Same(exception, thrown);
    }

    [Fact]
    public async Task SendAsync_PropagatesCancellation_WithoutMapping()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new CreateCommand();
        var exception = new OperationCanceledException();

        _sender
            .SendAsync(command, cancellationToken)
            .ThrowsAsync(exception);

        // Act
        var thrown = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _decorator.SendAsync(command, cancellationToken));

        // Assert
        Assert.Same(exception, thrown);
        _mapper.DidNotReceiveWithAnyArgs().Map(default!);
    }

    [Fact]
    public async Task SendAsync_PreservesResult_WhenCommandSucceeds()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new UpdateCommand();
        var expected = Result.Success();

        _sender
            .SendAsync(command, cancellationToken)
            .Returns(expected);

        // Act
        var result = await _decorator.SendAsync(command, cancellationToken);

        // Assert
        Assert.Same(expected, result);
        _mapper.DidNotReceiveWithAnyArgs().Map(default!);
    }

    [Fact]
    public async Task SendAsync_PropagatesQueryExceptions_WithoutMapping()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var query = new GetQuery();
        var exception = new DbUpdateException();
        _sender
            .SendAsync(query, cancellationToken)
            .ThrowsAsync(exception);

        // Act
        var thrown = await Assert.ThrowsAsync<DbUpdateException>(() =>
            _decorator.SendAsync(query, cancellationToken));

        // Assert
        Assert.Same(exception, thrown);
        _mapper.DidNotReceiveWithAnyArgs().Map(default!);
    }

    private sealed record CreateCommand : ICommand<Guid>;

    private sealed record UpdateCommand : ICommand;

    private sealed record GetQuery : IQuery<Guid>;
}
