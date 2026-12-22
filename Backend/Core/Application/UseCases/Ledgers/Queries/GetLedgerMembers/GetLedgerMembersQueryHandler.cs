using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Queries.GetLedgerMembers;

internal sealed class
    GetLedgerMembersQueryHandler : IQueryHandler<GetLedgerMembersQuery, CursorPage<LedgerMemberDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerView _ledgerView;

    public GetLedgerMembersQueryHandler(IUserRepository userRepository, ILedgerView ledgerView)
    {
        _userRepository = userRepository;
        _ledgerView = ledgerView;
    }

    public async Task<Result<CursorPage<LedgerMemberDto>>> HandleAsync(
        GetLedgerMembersQuery query,
        CancellationToken cancellationToken)
    {
        if (!await _userRepository.ExistsByIdAsync(query.ActorId, cancellationToken))
        {
            return Result.Failure<CursorPage<LedgerMemberDto>>(UserErrors.NotFound);
        }

        if (await _ledgerView.GetForUserAsync(
                query.LedgerId,
                query.ActorId,
                cancellationToken) is null)
        {
            return Result.Failure<CursorPage<LedgerMemberDto>>(LedgerErrors.NotFound);
        }

        return Result.Success(
            await _ledgerView.GetMembersPageForUserAsync(
                query.LedgerId,
                query.ActorId,
                query.PageSize,
                query.Cursor,
                cancellationToken));
    }
}
