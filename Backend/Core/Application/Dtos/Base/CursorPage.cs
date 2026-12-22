namespace Application.Dtos.Base;

public sealed record CursorPage<T>(
    IReadOnlyList<T> Items,
    int PageSize,
    Guid? NextCursor)
{
    public bool HasNextPage => NextCursor.HasValue;

    public static CursorPage<T> Create(
        IReadOnlyList<T> rows,
        int pageSize,
        Func<T, Guid> idSelector)
    {
        if (rows.Count <= pageSize)
        {
            return new(rows, pageSize, null);
        }

        IReadOnlyList<T> items = [.. rows.Take(pageSize)];

        return new(items, pageSize, idSelector(items[^1]));
    }
}
