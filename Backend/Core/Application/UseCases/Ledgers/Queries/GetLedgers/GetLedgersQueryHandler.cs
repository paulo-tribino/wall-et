using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Queries.GetLedgers;

internal sealed class GetLedgersQueryHandler : IQueryHandler<GetLedgersQuery, CursorPage<LedgerDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerView _ledgerView;

    public GetLedgersQueryHandler(IUserRepository userRepository, ILedgerView ledgerView)
    {
        _userRepository = userRepository;
        _ledgerView = ledgerView;
    }

    public async Task<Result<CursorPage<LedgerDto>>> HandleAsync(GetLedgersQuery query,
        CancellationToken cancellationToken)
    {
        if (!await _userRepository.ExistsByIdAsync(query.ActorId, cancellationToken))
        {
            return Result.Failure<CursorPage<LedgerDto>>(UserErrors.NotFound);
        }

        return Result.Success(
            await _ledgerView.GetPageForUserAsync(
                query.ActorId,
                query.PageSize,
                query.Cursor,
                cancellationToken));
    }
}
