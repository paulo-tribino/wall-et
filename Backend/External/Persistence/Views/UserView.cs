using Application.Abstractions.Database;
using Application.Abstractions.Views;
using Application.Dtos;
using Application.Dtos.Base;
using Microsoft.EntityFrameworkCore;
using Persistence.Extensions;

namespace Persistence.Views;

internal sealed class UserView : IUserView
{
    private readonly IApplicationDbContext _context;

    public UserView(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Users
            .Where(u => u.Id == id && !u.DeletedAt.HasValue)
            .Select(u =>
                new UserDto(
                    u.Id,
                    u.Name,
                    u.Username,
                    u.Email))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CursorPage<UserDto>> GetPageAsync(
        int pageSize,
        Guid? cursor,
        CancellationToken cancellationToken)
    {
        var users = _context.Users
            .Where(u => !u.DeletedAt.HasValue);

        if (cursor is { } after)
        {
            users = users.Where(u => u.Id > after);
        }

        return await users
            .OrderBy(u => u.Id)
            .Select(u =>
                new UserDto(
                    u.Id,
                    u.Name,
                    u.Username,
                    u.Email))
            .ToCursorPageAsync(
                pageSize,
                user => user.Id,
                cancellationToken);
    }
}
