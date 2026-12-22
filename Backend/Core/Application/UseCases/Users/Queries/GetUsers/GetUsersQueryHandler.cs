using Application.Abstractions.Messaging;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Domain.Errors.Users;
using SharedKernel;

namespace Application.UseCases.Users.Queries.GetUsers;

internal sealed class GetUsersQueryHandler : IQueryHandler<GetUsersQuery, CursorPage<UserDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserView _userView;

    public GetUsersQueryHandler(IUserRepository userRepository, IUserView userView)
    {
        _userRepository = userRepository;
        _userView = userView;
    }

    public async Task<Result<CursorPage<UserDto>>> HandleAsync(
        GetUsersQuery query,
        CancellationToken cancellationToken)
    {
        if (!await _userRepository.ExistsByIdAsync(query.ActorId, cancellationToken))
        {
            return Result.Failure<CursorPage<UserDto>>(UserErrors.InactiveActor);
        }

        var users = await _userView.GetPageAsync(
            query.PageSize,
            query.Cursor,
            cancellationToken);

        return Result.Success(users);
    }
}
