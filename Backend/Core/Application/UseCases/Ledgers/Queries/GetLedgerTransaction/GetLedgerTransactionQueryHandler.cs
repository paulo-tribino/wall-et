using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Queries.GetLedgerTransaction;

internal sealed class GetLedgerTransactionQueryHandler : IQueryHandler<GetLedgerTransactionQuery, LedgerTransactionDto>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly ILedgerTransactionView _ledgerTransactionView;

    public GetLedgerTransactionQueryHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        ILedgerTransactionView ledgerTransactionView)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _ledgerTransactionView = ledgerTransactionView;
    }

    public async Task<Result<LedgerTransactionDto>> HandleAsync(
        GetLedgerTransactionQuery query,
        CancellationToken cancellationToken)
    {
        if (!await _userRepository.ExistsByIdAsync(query.ActorId, cancellationToken))
        {
            return Result.Failure<LedgerTransactionDto>(UserErrors.NotFound);
        }

        if (!await _ledgerRepository.ExistsForUserAsync(
                query.LedgerId,
                query.ActorId,
                cancellationToken))
        {
            return Result.Failure<LedgerTransactionDto>(LedgerErrors.NotFound);
        }

        var ledgerTransaction = await _ledgerTransactionView.GetForUserAsync(
            query.LedgerId,
            query.TransactionId,
            query.ActorId,
            cancellationToken);

        if (ledgerTransaction is null)
        {
            return Result.Failure<LedgerTransactionDto>(TransactionErrors.NotFound);
        }

        return Result.Success(ledgerTransaction);
    }
}
