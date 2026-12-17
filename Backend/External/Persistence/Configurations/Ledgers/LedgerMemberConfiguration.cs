using Domain.Entities.Ledgers;
using Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Ledgers;

internal sealed class LedgerMemberConfiguration : IEntityTypeConfiguration<LedgerMember>
{
    public void Configure(EntityTypeBuilder<LedgerMember> builder)
    {
        builder
            .ToTable(TableNames.LedgerMembers)
            .HasKey(member => member.Id);

        builder
            .Property(member => member.Role)
            .HasConversion<string>()
            .IsRequired();

        builder
            .HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(member => member.LedgerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(member => new { member.LedgerId, member.UserId })
            .IsUnique()
            .HasFilter(IndexFilters.ActiveMembership);
    }
}
