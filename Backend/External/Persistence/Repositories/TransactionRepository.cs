using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Domain.Entities.Goals;
using Domain.Entities.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Repositories;

internal sealed class TransactionRepository : ITransactionRepository
{
    private readonly IApplicationDbContext _context;

    public TransactionRepository(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        await _context.Transactions.AddAsync(transaction, cancellationToken);
    }

    public async Task<Transaction?> GetWithActiveMovementsAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        return await _context.Transactions
            .Where(transaction =>
                transaction.Id == transactionId &&
                !transaction.DeletedAt.HasValue)
            .Include(transaction => transaction.LedgerMovements.Where(movement =>
                !movement.DeletedAt.HasValue))
            .Include(transaction => transaction.GoalMovements.Where(movement =>
                !movement.DeletedAt.HasValue))
            .AsSingleQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetAffectedLedgerIdsAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var movementLedgerIds = _context.LedgerMovements
            .Where(movement =>
                movement.TransactionId == transactionId &&
                !movement.DeletedAt.HasValue)
            .Select(movement => movement.LedgerId);

        var ledgerIdsByGoalId = AffectedGoals(transactionId)
            .Select(goal => goal.LedgerId);

        return await movementLedgerIds
            .Union(ledgerIdsByGoalId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> GetLedgerIdsByGoalIdAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        return await AffectedGoals(transactionId)
            .Select(goal => new { goal.Id, goal.LedgerId })
            .ToDictionaryAsync(
                goal => goal.Id,
                goal => goal.LedgerId,
                cancellationToken);
    }

    private IQueryable<Goal> AffectedGoals(Guid transactionId)
    {
        return _context.Goals.Where(goal =>
            _context.GoalMovements.Any(movement =>
                movement.GoalId == goal.Id &&
                movement.TransactionId == transactionId &&
                !movement.DeletedAt.HasValue));
    }
}
