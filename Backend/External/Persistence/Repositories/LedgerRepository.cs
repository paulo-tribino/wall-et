using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Domain.Entities.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Repositories;

internal sealed class LedgerRepository : ILedgerRepository
{
    private readonly IApplicationDbContext _context;

    public LedgerRepository(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Ledger ledger, CancellationToken cancellationToken)
    {
        await _context.Ledgers.AddAsync(ledger, cancellationToken);
    }

    public async Task<bool> ExistsForUserAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await ActiveLedgersForUser(userId)
            .AnyAsync(ledger =>
                    ledger.Id == ledgerId,
                cancellationToken);
    }

    public async Task<Ledger?> GetWithMembersAsync(Guid ledgerId, CancellationToken cancellationToken)
    {
        return await ActiveLedgersWithActiveMembers()
            .FirstOrDefaultAsync(ledger =>
                    ledger.Id == ledgerId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Ledger>> GetManyWithMembersAsync(
        IReadOnlyCollection<Guid> ledgerIds,
        CancellationToken cancellationToken)
    {
        return await ActiveLedgersWithActiveMembers()
            .Where(ledger => ledgerIds.Contains(ledger.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Ledger>> GetWithMembersForUserAsync(Guid userId,
        CancellationToken cancellationToken)
    {
        return await ActiveLedgersForUser(userId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveLedgerIdsForUserAsync(Guid userId,
        CancellationToken cancellationToken)
    {
        return await ActiveLedgersForUser(userId)
            .Select(ledger => ledger.Id)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Ledger> ActiveLedgersWithActiveMembers()
    {
        return _context.Ledgers
            .Where(ledger =>
                !ledger.DeletedAt.HasValue)
            .Include(ledger => ledger.Members.Where(member =>
                !member.DeletedAt.HasValue &&
                _context.Users.Any(user =>
                    user.Id == member.UserId &&
                    !user.DeletedAt.HasValue)));
    }

    private IQueryable<Ledger> ActiveLedgersForUser(Guid userId)
    {
        return ActiveLedgersWithActiveMembers()
            .Where(ledger => ledger.Members.Any(member =>
                member.UserId == userId &&
                !member.DeletedAt.HasValue));
    }
}
