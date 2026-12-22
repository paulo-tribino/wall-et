using Application.Errors;
using Application.UseCases.Ledgers.Commands.RemoveLedgerMember;

namespace Application.UnitTests.Ledgers.Commands.RemoveLedgerMember;

public sealed class RemoveLedgerMemberCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = new RemoveLedgerMemberCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.Empty);

        // Act
        var result = new RemoveLedgerMemberCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }
}
