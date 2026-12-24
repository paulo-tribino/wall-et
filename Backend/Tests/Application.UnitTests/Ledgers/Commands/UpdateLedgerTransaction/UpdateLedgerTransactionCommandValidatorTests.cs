using Application.Errors;
using Application.UseCases.Ledgers.Commands.UpdateLedgerTransaction;
using Domain.Enums;
using Domain.Errors.Ledgers;

namespace Application.UnitTests.Ledgers.Commands.UpdateLedgerTransaction;

public sealed class UpdateLedgerTransactionCommandValidatorTests
{
    private readonly UpdateLedgerTransactionCommandValidator _validator = new();

    public static TheoryData<DateTime> UnstorableDates => new()
    {
        DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc),
        new DateTime(1, 1, 1, 23, 59, 59, DateTimeKind.Utc),
        new DateTime(9999, 12, 31, 0, 0, 0, DateTimeKind.Utc),
        DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc)
    };

    public static TheoryData<DateTime> StorableDates => new()
    {
        new DateTime(1, 1, 2, 0, 0, 0, DateTimeKind.Utc),
        new DateTime(9999, 12, 30, 23, 59, 59, DateTimeKind.Utc)
    };

    [Theory]
    [InlineData(MovementType.Inflow)]
    [InlineData(MovementType.Outflow)]
    public void Validate_ReturnsSuccess_WhenCommandIsValid(MovementType type)
    {
        // Arrange
        var command = CreateValidCommand() with { Type = type };

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReturnsError_WhenActorIdIsEmpty()
    {
        // Arrange
        var command = CreateValidCommand() with { ActorId = Guid.Empty };

        // Act
        var result = _validator.Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.ActorIdRequired.Description, error.ErrorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((MovementType)99)]
    public void Validate_ReturnsError_WhenTypeIsMissingOrUndefined(MovementType? type)
    {
        // Arrange
        var command = CreateValidCommand() with { Type = type };

        // Act
        var result = _validator.Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(LedgerMovementErrors.InvalidType.Description, error.ErrorMessage);
    }

    [Fact]
    public void Validate_ReturnsError_WhenDescriptionContainsNullCharacter()
    {
        // Arrange
        var command = CreateValidCommand() with { Description = "Null\0character" };

        // Act
        var result = _validator.Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.NullCharacterNotAllowed.Description, error.ErrorMessage);
    }

    [Theory]
    [MemberData(nameof(UnstorableDates))]
    public void Validate_ReturnsError_WhenDateIsNotStorable(DateTime occurredAt)
    {
        // Arrange
        var command = CreateValidCommand() with { OccurredAt = occurredAt };

        // Act
        var result = _validator.Validate(command);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.DateOutOfRange.Description, error.ErrorMessage);
    }

    [Theory]
    [MemberData(nameof(StorableDates))]
    public void Validate_Succeeds_WhenDateIsStorable(DateTime occurredAt)
    {
        // Arrange
        var command = CreateValidCommand() with { OccurredAt = occurredAt };

        // Act
        var result = _validator.Validate(command);

        // Assert
        Assert.True(result.IsValid);
    }

    private static UpdateLedgerTransactionCommand CreateValidCommand()
    {
        return new UpdateLedgerTransactionCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Groceries",
            25m,
            new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
            MovementType.Outflow,
            null,
            Guid.NewGuid());
    }
}
