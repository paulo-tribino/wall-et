using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;

namespace Application.UseCases.Ledgers.Queries.GetLedgers;

public sealed record GetLedgersQuery(
    Guid ActorId,
    int PageSize = CursorPaging.DefaultPageSize,
    Guid? Cursor = null) : IQuery<CursorPage<LedgerDto>>;
