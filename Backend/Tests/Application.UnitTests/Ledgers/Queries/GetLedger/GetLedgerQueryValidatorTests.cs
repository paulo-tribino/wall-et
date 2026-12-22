using Application.Errors;
using Application.UseCases.Ledgers.Queries.GetLedger;

namespace Application.UnitTests.Ledgers.Queries.GetLedger;

public sealed class GetLedgerQueryValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = new GetLedgerQuery(Guid.NewGuid(), Guid.Empty);

        // Act
        var result = new GetLedgerQueryValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }
}
