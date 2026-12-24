using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Repositories;

internal sealed class CategoryRepository : ICategoryRepository
{
    private readonly IApplicationDbContext _context;

    public CategoryRepository(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsAvailableForLedgerAsync(
        Guid categoryId,
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        return await _context.Categories
            .AnyAsync(category =>
                    category.Id == categoryId &&
                    !category.DeletedAt.HasValue &&
                    (!category.LedgerId.HasValue || category.LedgerId == ledgerId),
                cancellationToken);
    }
}
