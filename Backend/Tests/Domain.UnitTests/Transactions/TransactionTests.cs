using Domain.Constants;
using Domain.Entities.Transactions;
using Domain.Errors.Transactions;

namespace Domain.UnitTests.Transactions;

public sealed class TransactionTests
{
    [Fact]
    public void Create_ReturnsTransaction_WhenValuesAreValid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var occurredAt = DateTime.UtcNow;
        var description = new string('d', FinancialFieldLengths.Description);

        // Act
        var result = Transaction.Create(
            description,
            123.4567m,
            occurredAt,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var transaction = Assert.IsType<Transaction>(result.Value);

        Assert.NotEqual(Guid.Empty, transaction.Id);
        Assert.Equal(description, transaction.Description);
        Assert.Equal(123.4567m, transaction.Amount);
        Assert.Equal(occurredAt, transaction.OccurredAt);
        Assert.Equal(actorId, transaction.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, transaction.CreatedAt.Kind);
    }

    [Fact]
    public void Create_ReturnsError_WhenDescriptionIsTooLong()
    {
        // Arrange
        var description = new string('d', FinancialFieldLengths.Description + 1);

        // Act
        var result = Transaction.Create(
            description,
            1,
            DateTime.UtcNow,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InvalidDescription, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ReturnsError_WhenAmountIsNotPositive(int amount)
    {
        // Arrange
        var occurredAt = DateTime.UtcNow;

        // Act
        var result = Transaction.Create(
            "Transaction",
            amount,
            occurredAt,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InvalidAmount, result.Error);
    }

    [Fact]
    public void Create_ReturnsError_WhenTimestampIsNotUtc()
    {
        // Arrange
        var occurredAt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

        // Act
        var result = Transaction.Create(
            "Transaction",
            1,
            occurredAt,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.InvalidTimestamp, result.Error);
    }
}
