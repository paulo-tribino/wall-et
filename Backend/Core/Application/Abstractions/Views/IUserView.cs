using Application.Dtos;
using Application.Dtos.Base;

namespace Application.Abstractions.Views;

public interface IUserView
{
    Task<UserDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<CursorPage<UserDto>> GetPageAsync(
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken);
}
