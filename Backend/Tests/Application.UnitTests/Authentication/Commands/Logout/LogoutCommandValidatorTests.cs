using Application.Abstractions.Messaging;
using Application.UseCases.Authentication.Commands.Logout;
using FluentValidation;
using NSubstitute;

namespace Application.UnitTests.Authentication.Commands.Logout;

public sealed class LogoutCommandValidatorTests
{
    private readonly ISender _innerSender;
    private readonly ValidationSenderDecorator _sender;

    public LogoutCommandValidatorTests()
    {
        _innerSender = Substitute.For<ISender>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider
            .GetService(typeof(IValidator<LogoutCommand>))
            .Returns(new LogoutCommandValidator());

        _sender = new ValidationSenderDecorator(_innerSender, serviceProvider);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_InvalidRefreshTokenIsRejectedWithoutInvokingHandler(string? refreshToken)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var command = new LogoutCommand(refreshToken!);

        // Act
        var result = await _sender.SendAsync(command, cancellationToken);

        // Assert
        Assert.True(result.IsFailure);

        await _innerSender.DidNotReceive().SendAsync(command, cancellationToken);
    }
}
