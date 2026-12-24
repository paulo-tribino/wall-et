using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using Domain.Services;
using SharedKernel;

namespace Application.UseCases.Ledgers.Commands.DeleteLedgerTransaction;

internal sealed class DeleteLedgerTransactionCommandHandler : ICommandHandler<DeleteLedgerTransactionCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteLedgerTransactionCommandHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        ITransactionRepository transactionRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _transactionRepository = transactionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(
        DeleteLedgerTransactionCommand command,
        CancellationToken cancellationToken)
    {
        await using var databaseTransaction = await _unitOfWork.BeginLockedTransactionAsync(
            cancellationToken,
            UserLock.GetKey(command.ActorId));

        if (!await _userRepository.ExistsByIdAsync(command.ActorId, cancellationToken))
        {
            return Result.Failure(UserErrors.NotFound);
        }

        var affectedLedgerIds = await _transactionRepository.GetAffectedLedgerIdsAsync(
            command.TransactionId,
            cancellationToken);

        var ledgerIds = affectedLedgerIds
            .Union([command.LedgerId])
            .ToArray();

        await databaseTransaction.AcquireLocksAsync(cancellationToken, LedgerLock.GetOrderedKeys(ledgerIds));

        var ledgers = await _ledgerRepository.GetManyWithMembersAsync(ledgerIds, cancellationToken);

        var transaction = await _transactionRepository.GetWithActiveMovementsAsync(
            command.TransactionId,
            cancellationToken);

        var ledger = ledgers.FirstOrDefault(ledger => ledger.Id == command.LedgerId);
        if (ledger is null)
        {
            return Result.Failure(LedgerErrors.NotFound);
        }

        var membership = ledger.EnsureCanRecord(command.ActorId);
        if (membership.IsFailure)
        {
            return membership;
        }

        if (transaction?.FindActiveLedgerMovement(command.LedgerId) is not { } movement)
        {
            return Result.Failure(TransactionErrors.NotFound);
        }

        var permission = ledger.EnsureCanChangeMovement(command.ActorId, movement.CreatedBy);
        if (permission.IsFailure)
        {
            return permission;
        }

        var ledgerIdsByGoalId = await _transactionRepository.GetLedgerIdsByGoalIdAsync(
            transaction.Id,
            cancellationToken);

        var sharedPermission = TransactionPermissionService.EnsureCanChangeEveryMovement(
            transaction,
            ledgers,
            ledgerIdsByGoalId,
            command.ActorId);

        if (sharedPermission.IsFailure)
        {
            return sharedPermission;
        }

        transaction.Delete(command.ActorId);

        await databaseTransaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
