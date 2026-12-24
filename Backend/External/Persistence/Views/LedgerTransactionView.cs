using Application.Abstractions.Database;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Microsoft.EntityFrameworkCore;
using Persistence.Extensions;

namespace Persistence.Views;

internal sealed class LedgerTransactionView : ILedgerTransactionView
{
    private readonly IApplicationDbContext _context;

    public LedgerTransactionView(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CursorPage<LedgerTransactionDto>?> GetPageForUserAsync(
        Guid ledgerId,
        Guid userId,
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken)
    {
        var transactions = ActiveTransactions();

        if (cursor is { } after)
        {
            var afterDate = await GetCursorDateAsync(
                ledgerId,
                after,
                cancellationToken);

            if (afterDate is null)
            {
                return null;
            }

            transactions = transactions.Where(transaction =>
                transaction.OccurredAt < afterDate ||
                (transaction.OccurredAt == afterDate && transaction.Id < after));
        }

        return await ToLedgerTransactionDtos(
                transactions,
                ledgerId,
                userId)
            .ToCursorPageAsync(
                pageSize,
                transaction => transaction.Id,
                cancellationToken);
    }

    public async Task<LedgerTransactionDto?> GetForUserAsync(
        Guid ledgerId,
        Guid transactionId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var transactions = ActiveTransactions()
            .Where(transaction => transaction.Id == transactionId);

        return await ToLedgerTransactionDtos(
                transactions,
                ledgerId,
                userId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<DateTime?> GetCursorDateAsync(
        Guid ledgerId,
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        // Includes deleted rows, so a cursor still works after its transaction is deleted. Limited to the ledger,
        // so a cursor cannot reveal the date of another ledger's transaction.
        return await _context.Transactions
            .Where(transaction =>
                transaction.Id == transactionId &&
                _context.LedgerMovements.Any(movement =>
                    movement.TransactionId == transaction.Id &&
                    movement.LedgerId == ledgerId))
            .Select(transaction => (DateTime?)transaction.OccurredAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private IQueryable<Transaction> ActiveTransactions()
    {
        return _context.Transactions.Where(transaction => !transaction.DeletedAt.HasValue);
    }

    private IQueryable<Ledger> ActiveLedgersForUser(Guid userId)
    {
        return _context.Ledgers.Where(ledger =>
            !ledger.DeletedAt.HasValue &&
            _context.LedgerMembers.Any(member =>
                member.LedgerId == ledger.Id &&
                member.UserId == userId &&
                !member.DeletedAt.HasValue) &&
            _context.Users.Any(user =>
                user.Id == userId &&
                !user.DeletedAt.HasValue));
    }

    private IQueryable<LedgerTransactionDto> ToLedgerTransactionDtos(
        IQueryable<Transaction> transactions,
        Guid ledgerId,
        Guid userId)
    {
        return from
                ledger in ActiveLedgersForUser(userId)
            join
                movement in _context.LedgerMovements on ledger.Id equals movement.LedgerId
            join
                transaction in transactions on movement.TransactionId equals transaction.Id
            where
                ledger.Id == ledgerId &&
                !movement.DeletedAt.HasValue
            orderby
                transaction.OccurredAt descending,
                transaction.Id descending
            select new LedgerTransactionDto(
                transaction.Id,
                transaction.Description,
                transaction.Amount,
                transaction.OccurredAt,
                movement.Type,
                movement.CategoryId,
                movement.CreatedBy);
    }
}
