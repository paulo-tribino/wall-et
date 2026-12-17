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
            .HasPrecision(19, 4);

        builder
            .Property(transaction => transaction.OccurredAt)
            .HasColumnType(ColumnTypes.TimestampWithTimeZone);
    }
}
