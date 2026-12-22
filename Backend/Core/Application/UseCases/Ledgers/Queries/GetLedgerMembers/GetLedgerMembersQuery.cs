using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;

namespace Application.UseCases.Ledgers.Queries.GetLedgerMembers;

public sealed record GetLedgerMembersQuery(
    Guid LedgerId,
    Guid ActorId,
    int PageSize = CursorPaging.DefaultPageSize,
    Guid? Cursor = null) : IQuery<CursorPage<LedgerMemberDto>>;
