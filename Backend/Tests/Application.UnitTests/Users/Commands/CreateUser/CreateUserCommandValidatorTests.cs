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

    [Theory]
    [InlineData("Null\0character", "username", "user@example.com")]
    [InlineData("Name", "null\0character", "user@example.com")]
    [InlineData("Name", "username", "null\0character@example.com")]
    public void Validate_ReturnsError_WhenTextContainsNullCharacter(
        string name,
        string username,
        string email)
    {
        // Arrange
        var command = new CreateUserCommand(
            name,
            username,
            email,
            "long-enough-password",
            createdBy: null);

        // Act
        var result = new CreateUserCommandValidator().Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.NullCharacterNotAllowed.Description, error.ErrorMessage);
    }
}
