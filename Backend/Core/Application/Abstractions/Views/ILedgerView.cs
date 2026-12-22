using Application.Dtos;
using Application.Dtos.Base;

namespace Application.Abstractions.Views;

public interface ILedgerView
{
    Task<CursorPage<LedgerDto>> GetPageForUserAsync(
        Guid userId,
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken);

    Task<LedgerDto?> GetForUserAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<CursorPage<LedgerMemberDto>> GetMembersPageForUserAsync(
        Guid ledgerId,
        Guid userId,
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken);
}
