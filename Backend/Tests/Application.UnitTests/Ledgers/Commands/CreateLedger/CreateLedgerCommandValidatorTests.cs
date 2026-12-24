using Application.Errors;
using Application.UseCases.Ledgers.Commands.CreateLedger;

namespace Application.UnitTests.Ledgers.Commands.CreateLedger;

public sealed class CreateLedgerCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = new CreateLedgerCommand(
            "Home",
            null,
            "EUR",
            Guid.Empty);

        // Act
        var result = new CreateLedgerCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }

    [Theory]
    [InlineData("Null\0character", null)]
    [InlineData("Home", "Null\0character")]
    public void Validate_ReturnsError_WhenTextContainsNullCharacter(string name, string? description)
    {
        // Arrange
        var request = new CreateLedgerCommand(
            name,
            description,
            "EUR",
            Guid.NewGuid());

        // Act
        var result = new CreateLedgerCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.NullCharacterNotAllowed.Description, error.ErrorMessage);
    }
}
