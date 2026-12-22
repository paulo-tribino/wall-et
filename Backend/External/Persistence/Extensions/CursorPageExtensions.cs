using Application.Dtos.Base;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Extensions;

internal static class CursorPageExtensions
{
    public static async Task<CursorPage<T>> ToCursorPageAsync<T>(
        this IQueryable<T> query,
        int pageSize,
        Func<T, Guid> idSelector,
        CancellationToken cancellationToken)
    {
        var rows = await query
            .Take(pageSize + 1)
            .ToListAsync(cancellationToken);

        return CursorPage<T>.Create(rows, pageSize, idSelector);
    }
}
