using Application.Abstractions.Authentication;
using Application.Abstractions.Database;
using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Locks;
using SharedKernel;

namespace Application.UseCases.Authentication.Commands.Logout;

internal sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand>
{
    private readonly IRefreshTokenProvider _refreshTokenProvider;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LogoutCommandHandler(
        IRefreshTokenProvider refreshTokenProvider,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork)
    {
        _refreshTokenProvider = refreshTokenProvider;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(
        LogoutCommand command,
        CancellationToken cancellationToken)
    {
        var tokenHash = _refreshTokenProvider.Hash(command.refreshToken);

        var familyId = await _refreshTokenRepository.GetFamilyIdByHashAsync(tokenHash, cancellationToken);
        if (familyId is null)
        {
            return Result.Success();
        }

        await using (var transaction = await _unitOfWork.BeginLockedTransactionAsync(
                         cancellationToken,
                         RefreshTokenFamilyLock.GetKey(familyId.Value)))
        {
            await _refreshTokenRepository.RevokeFamilyAsync(
                familyId.Value,
                DateTime.UtcNow,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        return Result.Success();
    }
}
