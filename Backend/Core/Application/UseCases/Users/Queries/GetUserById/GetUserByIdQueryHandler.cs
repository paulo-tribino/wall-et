using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Users.Queries.GetUserById;

internal sealed class GetUserByIdQueryHandler : IQueryHandler<GetUserByIdQuery, UserDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserView _userView;

    public GetUserByIdQueryHandler(IUserRepository userRepository, IUserView userView)
    {
        _userRepository = userRepository;
        _userView = userView;
    }

    public async Task<Result<UserDto>> HandleAsync(
        GetUserByIdQuery query,
        CancellationToken cancellationToken)
    {
        if (!await _userRepository.ExistsByIdAsync(query.ActorId, cancellationToken))
        {
            return Result.Failure<UserDto>(UserErrors.InactiveActor);
        }

        var user = await _userView.GetByIdAsync(query.userId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<UserDto>(UserErrors.NotFound);
        }

        return Result.Success(user);
    }
}
