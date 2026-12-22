using Application.Errors;
using Application.UseCases.Ledgers.Commands.UpdateLedger;

namespace Application.UnitTests.Ledgers.Commands.UpdateLedger;

public sealed class UpdateLedgerCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = new UpdateLedgerCommand(
            Guid.NewGuid(),
            "Home",
            null,
            "EUR",
            Guid.Empty);

        // Act
        var result = new UpdateLedgerCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }
}
