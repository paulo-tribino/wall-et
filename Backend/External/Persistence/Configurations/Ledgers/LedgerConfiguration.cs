using Domain.Entities.Ledgers;
using Domain.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Ledgers;

internal sealed class LedgerConfiguration : IEntityTypeConfiguration<Ledger>
{
    public void Configure(EntityTypeBuilder<Ledger> builder)
    {
        builder
            .ToTable(TableNames.Ledgers)
            .HasKey(ledger => ledger.Id);

        builder
            .Property(ledger => ledger.Name)
            .IsRequired()
            .HasMaxLength(FinancialFieldLengths.Name);

        builder
            .Property(ledger => ledger.Description)
            .HasMaxLength(FinancialFieldLengths.Description);

        builder
            .Property(ledger => ledger.Currency)
            .IsRequired()
            .HasMaxLength(FinancialFieldLengths.Currency)
            .IsFixedLength();

        builder
            .HasMany(ledger => ledger.Members)
            .WithOne()
            .HasForeignKey(member => member.LedgerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .Navigation(ledger => ledger.Members)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
