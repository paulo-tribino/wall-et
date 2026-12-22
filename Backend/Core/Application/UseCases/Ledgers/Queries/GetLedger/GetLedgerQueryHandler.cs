using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Queries.GetLedger;

internal sealed class GetLedgerQueryHandler : IQueryHandler<GetLedgerQuery, LedgerDto>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerView _ledgerView;

    public GetLedgerQueryHandler(IUserRepository userRepository, ILedgerView ledgerView)
    {
        _userRepository = userRepository;
        _ledgerView = ledgerView;
    }

    public async Task<Result<LedgerDto>> HandleAsync(GetLedgerQuery query, CancellationToken cancellationToken)
    {
        if (!await _userRepository.ExistsByIdAsync(query.ActorId, cancellationToken))
        {
            return Result.Failure<LedgerDto>(UserErrors.NotFound);
        }

        var ledger = await _ledgerView.GetForUserAsync(
            query.LedgerId,
            query.ActorId,
            cancellationToken);

        if (ledger is null)
        {
            return Result.Failure<LedgerDto>(LedgerErrors.NotFound);
        }

        return Result.Success(ledger);
    }
}
