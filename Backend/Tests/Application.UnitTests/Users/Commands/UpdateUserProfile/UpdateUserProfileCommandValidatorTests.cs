using Application.Errors;
using Application.UseCases.Users.Commands.UpdateUserProfile;

namespace Application.UnitTests.Users.Commands.UpdateUserProfile;

public sealed class UpdateUserProfileCommandValidatorTests
{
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
        var command = new UpdateUserProfileCommand(
            Guid.NewGuid(),
            name,
            username,
            email,
            Guid.NewGuid());

        // Act
        var result = new UpdateUserProfileCommandValidator().Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.NullCharacterNotAllowed.Description, error.ErrorMessage);
    }
}
