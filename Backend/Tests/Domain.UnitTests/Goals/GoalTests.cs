using Domain.Constants;
using Domain.Entities.Goals;
using Domain.Errors.Goals;

namespace Domain.UnitTests.Goals;

public sealed class GoalTests
{
    [Fact]
    public void Create_ReturnsGoalWithAudit_WhenValuesAreValid()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var name = new string('n', FinancialFieldLengths.Name);
        var description = new string('d', FinancialFieldLengths.Description);
        var date = new DateOnly(2030, 1, 1);

        // Act
        var result = Goal.Create(
            ledgerId,
            name,
            description,
            123.4567m,
            date,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var goal = Assert.IsType<Goal>(result.Value);

        Assert.NotEqual(Guid.Empty, goal.Id);
        Assert.Equal(7, goal.Id.Version);
        Assert.Equal(ledgerId, goal.LedgerId);
        Assert.Equal(name, goal.Name);
        Assert.Equal(description, goal.Description);
        Assert.Equal(123.4567m, goal.TargetAmount);
        Assert.Equal(date, goal.TargetDate);
        Assert.Equal(actorId, goal.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, goal.CreatedAt.Kind);
    }

    [Fact]
    public void Create_ReturnsGoal_WhenOptionalValuesAreNull()
    {
        // Arrange
        var ledgerId = Guid.NewGuid();

        // Act
        var result = Goal.Create(
            ledgerId,
            "Goal",
            null,
            1m,
            null,
            null);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Description);
        Assert.Null(result.Value.TargetDate);
        Assert.Null(result.Value.CreatedBy);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ReturnsError_WhenNameIsMissing(string? name)
    {
        // Arrange
        var ledgerId = Guid.NewGuid();

        // Act
        var result = Goal.Create(
            ledgerId,
            name!,
            null,
            1m,
            null,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(GoalErrors.InvalidName, result.Error);
    }

    [Fact]
    public void Create_ReturnsError_WhenNameIsTooLong()
    {
        // Arrange
        var name = new string('n', FinancialFieldLengths.Name + 1);

        // Act
        var result = Goal.Create(
            Guid.NewGuid(),
            name,
            null,
            1m,
            null,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(GoalErrors.InvalidName, result.Error);
    }

    [Fact]
    public void Create_ReturnsError_WhenDescriptionIsTooLong()
    {
        // Arrange
        var description = new string('d', FinancialFieldLengths.Description + 1);

        // Act
        var result = Goal.Create(
            Guid.NewGuid(),
            "Goal",
            description,
            1m,
            null,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(GoalErrors.InvalidDescription, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ReturnsError_WhenTargetAmountIsNotPositive(decimal amount)
    {
        // Arrange
        var ledgerId = Guid.NewGuid();

        // Act
        var result = Goal.Create(
            ledgerId,
            "Goal",
            null,
            amount,
            null,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(GoalErrors.InvalidTargetAmount, result.Error);
    }
}
