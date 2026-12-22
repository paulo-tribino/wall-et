using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Entities.Ledgers;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Ledgers.Commands.CreateLedger;

internal sealed class CreateLedgerCommandHandler : ICommandHandler<CreateLedgerCommand, Guid>
{
    private readonly IUserRepository _userRepository;
    private readonly ILedgerRepository _ledgerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateLedgerCommandHandler(
        IUserRepository userRepository,
        ILedgerRepository ledgerRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _ledgerRepository = ledgerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(CreateLedgerCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await _unitOfWork.BeginLockedTransactionAsync(
            cancellationToken,
            UserLock.GetKey(command.ActorId));

        if (!await _userRepository.ExistsByIdAsync(command.ActorId, cancellationToken))
        {
            return Result.Failure<Guid>(UserErrors.NotFound);
        }

        var result = Ledger.Create(
            command.Name,
            command.Description,
            command.Currency,
            command.ActorId);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        var ledger = result.Value!;

        await _ledgerRepository.AddAsync(ledger, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success(ledger.Id);
    }
}
