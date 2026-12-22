using Application.Errors;
using Application.UseCases.Ledgers.Commands.ChangeLedgerMemberRole;
using Domain.Enums;

namespace Application.UnitTests.Ledgers.Commands.ChangeLedgerMemberRole;

public sealed class ChangeLedgerMemberRoleCommandValidatorTests
{
    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = new ChangeLedgerMemberRoleCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            LedgerRole.Owner,
            Guid.Empty);

        // Act
        var result = new ChangeLedgerMemberRoleCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }
}
