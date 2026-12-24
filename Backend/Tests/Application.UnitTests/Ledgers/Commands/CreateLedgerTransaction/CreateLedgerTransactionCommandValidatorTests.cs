using Application.Errors;
using Application.UseCases.Ledgers.Commands.CreateLedgerTransaction;
using Domain.Enums;
using Domain.Errors.Ledgers;

namespace Application.UnitTests.Ledgers.Commands.CreateLedgerTransaction;

public sealed class CreateLedgerTransactionCommandValidatorTests
{
    public static TheoryData<DateTime> UnstorableDates => new()
    {
        DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc),
        new DateTime(1, 1, 1, 23, 59, 59, DateTimeKind.Utc),
        new DateTime(9999, 12, 31, 0, 0, 0, DateTimeKind.Utc),
        DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc)
    };

    public static TheoryData<DateTime> StorableDates => new()
    {
        new DateTime(1, 1, 2, 0, 0, 0, DateTimeKind.Utc), new DateTime(9999, 12, 30, 23, 59, 59, DateTimeKind.Utc)
    };

    [Theory]
    [InlineData(MovementType.Inflow)]
    [InlineData(MovementType.Outflow)]
    public void Validate_Succeeds_WhenValuesAreValid(MovementType type)
    {
        // Arrange
        var request = CreateCommand(type, Guid.NewGuid());

        // Act
        var result = new CreateLedgerTransactionCommandValidator().Validate(request);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var request = CreateCommand(MovementType.Inflow, Guid.Empty);

        // Act
        var result = new CreateLedgerTransactionCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((MovementType)99)]
    public void Validate_ReturnsError_WhenTypeIsMissingOrUnsupported(MovementType? type)
    {
        // Arrange
        var request = CreateCommand(type, Guid.NewGuid());

        // Act
        var result = new CreateLedgerTransactionCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(LedgerMovementErrors.InvalidType.Description, error.ErrorMessage);
    }

    [Fact]
    public void Validate_ReturnsError_WhenDescriptionContainsNullCharacter()
    {
        // Arrange
        var request = CreateCommand(
                MovementType.Inflow,
                Guid.NewGuid()) with
            {
                Description = "Null\0character"
            };

        // Act
        var result = new CreateLedgerTransactionCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.NullCharacterNotAllowed.Description, error.ErrorMessage);
    }

    [Theory]
    [MemberData(nameof(UnstorableDates))]
    public void Validate_ReturnsError_WhenDateIsNotStorable(DateTime occurredAt)
    {
        // Arrange
        var request = CreateCommand(
                MovementType.Inflow,
                Guid.NewGuid()) with
            {
                OccurredAt = occurredAt
            };

        // Act
        var result = new CreateLedgerTransactionCommandValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.DateOutOfRange.Description, error.ErrorMessage);
    }

    [Theory]
    [MemberData(nameof(StorableDates))]
    public void Validate_Succeeds_WhenDateIsStorable(DateTime occurredAt)
    {
        // Arrange
        var request = CreateCommand(
                MovementType.Inflow,
                Guid.NewGuid()) with
            {
                OccurredAt = occurredAt
            };

        // Act
        var result = new CreateLedgerTransactionCommandValidator().Validate(request);

        // Assert
        Assert.True(result.IsValid);
    }

    private static CreateLedgerTransactionCommand CreateCommand(MovementType? type, Guid actorId)
    {
        return new CreateLedgerTransactionCommand(
            Guid.NewGuid(),
            "Groceries",
            12.5m,
            DateTime.UtcNow,
            type,
            null,
            actorId);
    }
}
