using Application.Abstractions.Database;
using Domain.Entities.Authentication;
using Domain.Entities.Categories;
using Domain.Entities.Goals;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Persistence.DI;

namespace Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }

    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DbSet<Ledger> Ledgers { get; set; }

    public DbSet<LedgerMember> LedgerMembers { get; set; }

    public DbSet<Category> Categories { get; set; }

    public DbSet<Transaction> Transactions { get; set; }

    public DbSet<LedgerMovement> LedgerMovements { get; set; }

    public DbSet<Goal> Goals { get; set; }

    public DbSet<GoalMovement> GoalMovements { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasCollation(
            "case_insensitive",
            locale: "und-u-ks-level2",
            provider: "icu",
            deterministic: false);

        modelBuilder.ApplyConfigurationsFromAssembly(PersistanceAssembly.Assembly);
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        return Database.CanConnectAsync(cancellationToken);
    }
}
