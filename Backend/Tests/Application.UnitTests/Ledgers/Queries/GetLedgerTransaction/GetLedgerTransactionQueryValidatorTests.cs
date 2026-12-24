using Application.Errors;
using Application.UseCases.Ledgers.Queries.GetLedgerTransaction;

namespace Application.UnitTests.Ledgers.Queries.GetLedgerTransaction;

public sealed class GetLedgerTransactionQueryValidatorTests
{
    [Fact]
    public void Validate_Succeeds_WhenActorIdIsSet()
    {
        // Arrange
        var request = new GetLedgerTransactionQuery(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());

        // Act
        var result = new GetLedgerTransactionQueryValidator().Validate(request);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = new GetLedgerTransactionQuery(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.Empty);

        // Act
        var result = new GetLedgerTransactionQueryValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }
}
