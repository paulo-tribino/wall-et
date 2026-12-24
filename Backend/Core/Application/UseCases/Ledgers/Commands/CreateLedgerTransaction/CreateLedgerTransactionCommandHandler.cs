using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Entities.Transactions;
using Domain.Errors.Categories;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Commands.CreateLedgerTransaction;

internal sealed class CreateLedgerTransactionCommandHandler : ICommandHandler<CreateLedgerTransactionCommand, Guid>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateLedgerTransactionCommandHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        ICategoryRepository categoryRepository,
        ITransactionRepository transactionRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _categoryRepository = categoryRepository;
        _transactionRepository = transactionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(
        CreateLedgerTransactionCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _unitOfWork.BeginLockedTransactionAsync(
            cancellationToken,
            UserLock.GetKey(command.ActorId),
            LedgerLock.GetKey(command.LedgerId));

        if (!await _userRepository.ExistsByIdAsync(command.ActorId, cancellationToken))
        {
            return Result.Failure<Guid>(UserErrors.NotFound);
        }

        var ledger = await _ledgerRepository.GetWithMembersAsync(command.LedgerId, cancellationToken);
        if (ledger is null)
        {
            return Result.Failure<Guid>(LedgerErrors.NotFound);
        }

        var permission = ledger.EnsureCanRecord(command.ActorId);
        if (permission.IsFailure)
        {
            return Result.Failure<Guid>(permission.Error);
        }

        if (command.CategoryId is { } categoryId &&
            !await _categoryRepository.IsAvailableForLedgerAsync(
                categoryId,
                command.LedgerId,
                cancellationToken))
        {
            return Result.Failure<Guid>(CategoryErrors.NotAvailable);
        }

        var result = Transaction.Create(
            command.Description,
            command.Amount,
            command.OccurredAt,
            command.ActorId);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        var ledgerTransaction = result.Value!;

        var movement = ledgerTransaction.AddLedgerMovement(
            command.LedgerId,
            command.CategoryId,
            command.Type!.Value,
            command.ActorId);

        if (movement.IsFailure)
        {
            return Result.Failure<Guid>(movement.Error);
        }

        await _transactionRepository.AddAsync(ledgerTransaction, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success(ledgerTransaction.Id);
    }
}
