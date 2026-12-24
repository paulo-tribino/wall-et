using Application.Errors;
using Application.UseCases.Ledgers.Commands.DeleteLedgerTransaction;

namespace Application.UnitTests.Ledgers.Commands.DeleteLedgerTransaction;

public sealed class DeleteLedgerTransactionCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsSuccess_WhenCommandIsValid()
    {
        // Arrange
        var command = new DeleteLedgerTransactionCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());

        // Act
        var result = new DeleteLedgerTransactionCommandValidator().Validate(command);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var command = new DeleteLedgerTransactionCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.Empty);

        // Act
        var result = new DeleteLedgerTransactionCommandValidator().Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }
}
