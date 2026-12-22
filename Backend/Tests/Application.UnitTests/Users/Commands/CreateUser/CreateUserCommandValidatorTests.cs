using Application.Errors;
using Application.UseCases.Users.Commands.CreateUser;

namespace Application.UnitTests.Users.Commands.CreateUser;

public sealed class CreateUserCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenPasswordIsTooShort()
    {
        // Arrange
        var command = new CreateUserCommand(
            "Name",
            "username",
            "user@example.com",
            "short",
            createdBy: null);

        // Act
        var result = new CreateUserCommandValidator().Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(UserValidationErrors.PasswordTooShort.Description, error.ErrorMessage);
    }
}
