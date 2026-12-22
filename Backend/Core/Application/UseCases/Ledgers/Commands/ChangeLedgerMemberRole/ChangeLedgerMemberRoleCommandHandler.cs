using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Commands.ChangeLedgerMemberRole;

internal sealed class ChangeLedgerMemberRoleCommandHandler : ICommandHandler<ChangeLedgerMemberRoleCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeLedgerMemberRoleCommandHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(ChangeLedgerMemberRoleCommand command, CancellationToken cancellationToken)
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

        var result = ledger.ChangeMemberRole(
            command.ActorId,
            command.MemberId,
            command.Role!.Value);

        if (result.IsFailure)
        {
            return result;
        }

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
