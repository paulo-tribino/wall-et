using Domain.Constants;
using Domain.Entities.Ledgers;
using Domain.Errors.Ledgers;

namespace Domain.UnitTests.Ledgers;

public sealed class LedgerTests
{
    [Fact]
    public void Create_ReturnsLedgerWithAudit_WhenValuesAreValid()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var name = new string('n', FinancialFieldLengths.Name);
        var description = new string('d', FinancialFieldLengths.Description);

        // Act
        var result = Ledger.Create(
            name,
            description,
            "EUR",
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var ledger = Assert.IsType<Ledger>(result.Value);

        Assert.NotEqual(Guid.Empty, ledger.Id);
        Assert.Equal(name, ledger.Name);
        Assert.Equal(description, ledger.Description);
        Assert.Equal("EUR", ledger.Currency);
        Assert.Equal(actorId, ledger.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, ledger.CreatedAt.Kind);
    }

    [Fact]
    public void Create_ReturnsSuccess_WhenDescriptionIsNull()
    {
        // Arrange
        var actorId = Guid.NewGuid();

        // Act
        var result = Ledger.Create(
            "Ledger",
            null,
            "EUR",
            actorId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Description);
    }

    [Fact]
    public void Create_ReturnsError_WhenNameIsTooLong()
    {
        // Arrange
        var name = new string('n', FinancialFieldLengths.Name + 1);

        // Act
        var result = Ledger.Create(
            name,
            null,
            "EUR",
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidName, result.Error);
    }

    [Fact]
    public void Create_ReturnsError_WhenDescriptionIsTooLong()
    {
        // Arrange
        var description = new string('d', FinancialFieldLengths.Description + 1);

        // Act
        var result = Ledger.Create(
            "Ledger",
            description,
            "EUR",
            Guid.NewGuid());

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidDescription, result.Error);
    }

    [Theory]
    [InlineData("eur")]
    [InlineData("EU")]
    public void Create_ReturnsError_WhenCurrencyIsInvalid(string currency)
    {
        // Arrange
        var actorId = Guid.NewGuid();

        // Act
        var result = Ledger.Create(
            "Ledger",
            null,
            currency,
            actorId);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(LedgerErrors.InvalidCurrency, result.Error);
    }
}
