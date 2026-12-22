using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Users.Commands.UpdateUserProfile;

internal sealed class UpdateUserProfileCommandHandler : ICommandHandler<UpdateUserProfileCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserProfileCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(
        UpdateUserProfileCommand command,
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

        if (await _userRepository.ExistsByUsernameAsync(
                command.username,
                excludedUserId: user.Id,
                cancellationToken: cancellationToken))
        {
            return Result.Failure(UserErrors.UsernameAlreadyInUse);
        }

        if (await _userRepository.ExistsByEmailAsync(
                command.email,
                excludedUserId: user.Id,
                cancellationToken: cancellationToken))
        {
            return Result.Failure(UserErrors.EmailAlreadyInUse);
        }

        user.UpdateProfile(
            command.name,
            command.username,
            command.email,
            command.updatedBy);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
