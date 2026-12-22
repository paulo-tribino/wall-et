using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;

namespace Application.UseCases.Users.Queries.GetUsers;

public sealed record GetUsersQuery(
    Guid ActorId,
    int PageSize = CursorPaging.DefaultPageSize,
    Guid? Cursor = null) : IQuery<CursorPage<UserDto>>;
