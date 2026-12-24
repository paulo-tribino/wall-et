using Domain.Entities.Transactions;
using Domain.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Transactions;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder
            .ToTable(TableNames.Transactions, table => table.HasCheckConstraint(
                CheckConstraints.TransactionAmountName,
                CheckConstraints.TransactionAmountSql))
            .HasKey(transaction => transaction.Id);

        builder
            .Property(transaction => transaction.Description)
            .IsRequired()
            .HasMaxLength(FinancialFieldLengths.Description);

        builder
            .Property(transaction => transaction.Amount)
            .HasPrecision(FinancialAmountLimits.Precision, FinancialAmountLimits.Scale);

        builder
            .Property(transaction => transaction.OccurredAt)
            .HasColumnType(ColumnTypes.TimestampWithTimeZone);

        builder
            .HasMany(transaction => transaction.LedgerMovements)
            .WithOne()
            .HasForeignKey(movement => movement.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .Navigation(transaction => transaction.LedgerMovements)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder
            .HasMany(transaction => transaction.GoalMovements)
            .WithOne()
            .HasForeignKey(movement => movement.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .Navigation(transaction => transaction.GoalMovements)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
