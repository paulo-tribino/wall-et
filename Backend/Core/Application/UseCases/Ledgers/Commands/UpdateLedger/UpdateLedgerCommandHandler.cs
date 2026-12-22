using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Commands.UpdateLedger;

internal sealed class UpdateLedgerCommandHandler : ICommandHandler<UpdateLedgerCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateLedgerCommandHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(UpdateLedgerCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await _unitOfWork.BeginLockedTransactionAsync(
            cancellationToken,
            UserLock.GetKey(command.ActorId),
            LedgerLock.GetKey(command.LedgerId));

        if (!await _userRepository.ExistsByIdAsync(command.ActorId, cancellationToken))
        {
            return Result.Failure(UserErrors.NotFound);
        }

        var ledger = await _ledgerRepository.GetWithMembersAsync(command.LedgerId, cancellationToken);
        if (ledger is null)
        {
            return Result.Failure(LedgerErrors.NotFound);
        }

        var updateResult = ledger.Update(
            command.Name,
            command.Description,
            command.Currency,
            command.ActorId);

        if (updateResult.IsFailure)
        {
            return updateResult;
        }

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
