using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using Domain.Errors.Categories;
using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using Domain.Services;
using SharedKernel;

namespace Application.UseCases.Ledgers.Commands.UpdateLedgerTransaction;

internal sealed class UpdateLedgerTransactionCommandHandler : ICommandHandler<UpdateLedgerTransactionCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateLedgerTransactionCommandHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        ITransactionRepository transactionRepository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _transactionRepository = transactionRepository;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(
        UpdateLedgerTransactionCommand command,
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

        var type = command.Type!.Value;

        var hasDetailChanges = transaction.HasChanges(
            command.Description,
            command.Amount,
            command.OccurredAt);

        if (hasDetailChanges || movement.Type != type)
        {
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
        }

        if (!await CanUseCategoryAsync(
                movement,
                command.CategoryId,
                cancellationToken))
        {
            return Result.Failure(CategoryErrors.NotAvailable);
        }

        var change = ApplyChanges(
            transaction,
            command,
            type,
            hasDetailChanges);

        if (change.IsFailure)
        {
            return change;
        }

        await databaseTransaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<bool> CanUseCategoryAsync(
        LedgerMovement movement,
        Guid? categoryId,
        CancellationToken cancellationToken)
    {
        if (categoryId is null || categoryId == movement.CategoryId)
        {
            return true;
        }

        return await _categoryRepository.IsAvailableForLedgerAsync(
            categoryId.Value,
            movement.LedgerId,
            cancellationToken);
    }

    private static Result ApplyChanges(
        Transaction transaction,
        UpdateLedgerTransactionCommand command,
        MovementType type,
        bool hasDetailChanges)
    {
        if (hasDetailChanges)
        {
            var update = transaction.Update(
                command.Description,
                command.Amount,
                command.OccurredAt,
                command.ActorId);

            if (update.IsFailure)
            {
                return update;
            }
        }

        var typeChange = transaction.ChangeType(
            command.LedgerId,
            type,
            command.ActorId);

        if (typeChange.IsFailure)
        {
            return typeChange;
        }

        return transaction.ChangeCategory(
            command.LedgerId,
            command.CategoryId,
            command.ActorId);
    }
}
