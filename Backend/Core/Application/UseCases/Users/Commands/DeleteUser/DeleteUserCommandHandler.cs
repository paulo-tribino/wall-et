using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Errors.Users;
using SharedKernel;
using SharedKernel.Extensions;

namespace Application.UseCases.Users.Commands.DeleteUser;

internal sealed class DeleteUserCommandHandler : ICommandHandler<DeleteUserCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteUserCommandHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(
        DeleteUserCommand command,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _unitOfWork.BeginLockedTransactionAsync(
            cancellationToken,
            UserLock.GetKey(command.userId));

        var user = await _userRepository.GetByIdAsync(command.userId, cancellationToken);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        var discoveredLedgerIds = await _ledgerRepository.GetActiveLedgerIdsForUserAsync(
            user.Id,
            cancellationToken);

        if (!discoveredLedgerIds.IsNullOrEmpty())
        {
            await transaction.AcquireLocksAsync(
                cancellationToken,
                discoveredLedgerIds
                    .Select(LedgerLock.GetKey)
                    .Order(StringComparer.Ordinal)
                    .ToArray());
        }

        // Read after locking: memberships or ledgers that ended meanwhile are excluded.
        var ledgers = await _ledgerRepository.GetWithMembersForUserAsync(user.Id, cancellationToken);

        foreach (var ledger in ledgers)
        {
            var result = ledger.RemoveMemberForAccountDeletion(user.Id);
            if (result.IsFailure)
            {
                return result;
            }
        }

        user.Delete(command.deletedBy);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
