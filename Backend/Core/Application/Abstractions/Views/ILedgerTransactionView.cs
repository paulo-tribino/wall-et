using Application.Dtos;
using Application.Dtos.Base;

namespace Application.Abstractions.Views;

public interface ILedgerTransactionView
{
    Task<CursorPage<LedgerTransactionDto>?> GetPageForUserAsync(
        Guid ledgerId,
        Guid userId,
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken);

    Task<LedgerTransactionDto?> GetForUserAsync(
        Guid ledgerId,
        Guid transactionId,
        Guid userId,
        CancellationToken cancellationToken);
}
