using Application.Errors;
using Application.UseCases.Ledgers.Commands.DeleteLedger;

namespace Application.UnitTests.Ledgers.Commands.DeleteLedger;

public sealed class DeleteLedgerCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = new DeleteLedgerCommand(Guid.NewGuid(), Guid.Empty);

        // Act
        var result = new DeleteLedgerCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }
}
