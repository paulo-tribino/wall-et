using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Abstractions.Database;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; set; }

    DbSet<RefreshToken> RefreshTokens { get; set; }

    DbSet<Ledger> Ledgers { get; set; }

    DbSet<LedgerMember> LedgerMembers { get; set; }

    DbSet<Category> Categories { get; set; }

    DbSet<Transaction> Transactions { get; set; }

    DbSet<LedgerMovement> LedgerMovements { get; set; }

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
