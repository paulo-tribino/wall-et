using Domain.Constants;
using Domain.Entities.Categories;
using Domain.Errors.Categories;

namespace Domain.UnitTests.Categories;

public sealed class CategoryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_RetainsScopeAndAudit_WhenNameIsValid(bool hasLedger)
    {
        // Arrange
        Guid? ledgerId = hasLedger ? Guid.NewGuid() : null;
        var actorId = Guid.NewGuid();
        var name = new string('n', FinancialFieldLengths.Name);

        // Act
        var result = Category.Create(
            name,
            ledgerId,
            actorId);

        // Assert
        Assert.True(result.IsSuccess);

        var category = Assert.IsType<Category>(result.Value);

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal(name, category.Name);
        Assert.Equal(ledgerId, category.LedgerId);
        Assert.Equal(actorId, category.CreatedBy);
        Assert.Equal(DateTimeKind.Utc, category.CreatedAt.Kind);
    }

    [Fact]
    public void Create_ReturnsError_WhenNameIsTooLong()
    {
        // Arrange
        var name = new string('n', FinancialFieldLengths.Name + 1);

        // Act
        var result = Category.Create(
            name,
            null,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(CategoryErrors.InvalidName, result.Error);
    }
}
