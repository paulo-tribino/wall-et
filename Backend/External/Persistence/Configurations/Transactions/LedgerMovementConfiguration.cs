using Domain.Entities.Categories;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Transactions;

internal sealed class LedgerMovementConfiguration : IEntityTypeConfiguration<LedgerMovement>
{
    public void Configure(EntityTypeBuilder<LedgerMovement> builder)
    {
        builder
            .ToTable(TableNames.LedgerMovements)
            .HasKey(movement => movement.Id);

        builder
            .Property(movement => movement.Type)
            .HasConversion<string>()
            .IsRequired();

        builder
            .HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(movement => movement.LedgerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(movement => movement.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Category>()
            .WithMany()
            .HasForeignKey(movement => movement.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
