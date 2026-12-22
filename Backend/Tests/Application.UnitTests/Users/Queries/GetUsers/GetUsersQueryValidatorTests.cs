using Application.Dtos.Base;
using Application.Errors;
using Application.UseCases.Users.Queries.GetUsers;

namespace Application.UnitTests.Users.Queries.GetUsers;

public sealed class GetUsersQueryValidatorTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void Validate_Succeeds_WhenPageSizeIsWithinLimits(int pageSize)
    {
        // Arrange
        var request = new GetUsersQuery(Guid.NewGuid(), pageSize);

        // Act
        var result = new GetUsersQueryValidator().Validate(request);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReturnsError_WhenPageSizeIsZero()
    {
        // Arrange
        var pageSize = 0;
        var request = new GetUsersQuery(Guid.NewGuid(), pageSize);

        // Act
        var result = new GetUsersQueryValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.PageSizeOutOfRange.Description, error.ErrorMessage);
    }

    [Fact]
    public void Validate_ReturnsError_WhenPageSizeExceedsMaximum()
    {
        // Arrange
        var pageSize = 101;
        var request = new GetUsersQuery(Guid.NewGuid(), pageSize);

        // Act
        var result = new GetUsersQueryValidator().Validate(request);

        // Assert
        var error = Assert.Single(result.Errors);
        Assert.Equal(ValidationErrors.PageSizeTooLarge(CursorPaging.MaximumPageSize).Description, error.ErrorMessage);
    }
}
