using Application.Dtos.Base;

namespace Application.UnitTests.Pagination;

public sealed class CursorPageTests
{
    [Fact]
    public void Create_ReportsNextPage_WhenAnExtraRowWasFetched()
    {
        // Arrange
        Guid[] rows =
        [
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7()
        ];

        // Act
        var page = CursorPage<Guid>.Create(rows, 2, id => id);

        // Assert
        Assert.Equal(rows[..2], page.Items);
        Assert.Equal(2, page.PageSize);
        Assert.True(page.HasNextPage);
        Assert.Equal(rows[1], page.NextCursor);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Create_ReportsNoNextPage_WhenRowsFitThePage(int count)
    {
        // Arrange
        Guid[] rows = [.. Enumerable.Range(0, count).Select(_ => Guid.CreateVersion7())];

        // Act
        var page = CursorPage<Guid>.Create(rows, 2, id => id);

        // Assert
        Assert.Equal(rows, page.Items);
        Assert.False(page.HasNextPage);
        Assert.Null(page.NextCursor);
    }
}
