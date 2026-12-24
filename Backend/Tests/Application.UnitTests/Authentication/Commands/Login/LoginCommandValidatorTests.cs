using Application.Errors;
using Application.UseCases.Authentication.Commands.Login;

namespace Application.UnitTests.Authentication.Commands.Login;

public sealed class LoginCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenEmailContainsNullCharacter()
    {
        // Arrange
        var command = new LoginCommand("null\0character@example.com", "password");

        // Act
        var result = new LoginCommandValidator().Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.NullCharacterNotAllowed.Description, error.ErrorMessage);
    }
}
