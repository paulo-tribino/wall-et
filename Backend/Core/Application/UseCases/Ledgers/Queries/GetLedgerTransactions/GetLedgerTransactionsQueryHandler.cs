using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Application.Errors;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Queries.GetLedgerTransactions;

internal sealed class
    GetLedgerTransactionsQueryHandler
    : IQueryHandler<GetLedgerTransactionsQuery, CursorPage<LedgerTransactionDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly ILedgerTransactionView _ledgerTransactionView;

    public GetLedgerTransactionsQueryHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        ILedgerTransactionView ledgerTransactionView)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _ledgerTransactionView = ledgerTransactionView;
    }

    public async Task<Result<CursorPage<LedgerTransactionDto>>> HandleAsync(
        GetLedgerTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        if (!await _userRepository.ExistsByIdAsync(query.ActorId, cancellationToken))
        {
            return Result.Failure<CursorPage<LedgerTransactionDto>>(UserErrors.NotFound);
        }

        if (!await _ledgerRepository.ExistsForUserAsync(
                query.LedgerId,
                query.ActorId,
                cancellationToken))
        {
            return Result.Failure<CursorPage<LedgerTransactionDto>>(LedgerErrors.NotFound);
        }

        var page = await _ledgerTransactionView.GetPageForUserAsync(
            query.LedgerId,
            query.ActorId,
            query.PageSize,
            query.Cursor,
            cancellationToken);

        if (page is null)
        {
            return Result.Failure<CursorPage<LedgerTransactionDto>>(ValidationErrors.InvalidCursor);
        }

        return Result.Success(page);
    }
}
