using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;

namespace Application.UseCases.Ledgers.Queries.GetLedgerTransactions;

public sealed record GetLedgerTransactionsQuery(
    Guid LedgerId,
    Guid ActorId,
    int PageSize = CursorPaging.DefaultPageSize,
    Guid? Cursor = null) : IQuery<CursorPage<LedgerTransactionDto>>;
