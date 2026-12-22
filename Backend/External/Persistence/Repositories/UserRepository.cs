using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Repositories;

internal sealed class UserRepository : IUserRepository
{
    private readonly IApplicationDbContext _context;

    public UserRepository(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u =>
                    u.Id == id &&
                    !u.DeletedAt.HasValue,
                cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u =>
                    u.Email == email &&
                    !u.DeletedAt.HasValue,
                cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await _context.Users
            .AnyAsync(u =>
                    u.Email == email &&
                    !u.DeletedAt.HasValue,
                cancellationToken);
    }

    public async Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        return await _context.Users
            .AnyAsync(u =>
                    u.Username == username &&
                    !u.DeletedAt.HasValue,
                cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        Guid excludedUserId,
        CancellationToken cancellationToken)
    {
        return await _context.Users.AnyAsync(user =>
                user.Id != excludedUserId &&
                user.Email == email &&
                !user.DeletedAt.HasValue,
            cancellationToken);
    }

    public async Task<bool> ExistsByUsernameAsync(
        string username,
        Guid excludedUserId,
        CancellationToken cancellationToken)
    {
        return await _context.Users.AnyAsync(user =>
                user.Id != excludedUserId &&
                user.Username == username &&
                !user.DeletedAt.HasValue,
            cancellationToken);
    }

    public async Task<bool> ExistsByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Users
            .AnyAsync(user =>
                    user.Id == userId &&
                    !user.DeletedAt.HasValue,
                cancellationToken);
    }
}
