using Domain.Entities.Categories;
using Domain.Entities.Ledgers;
using Domain.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Categories;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder
            .ToTable(TableNames.Categories)
            .HasKey(category => category.Id);

        builder
            .Property(category => category.Name)
            .IsRequired()
            .HasMaxLength(FinancialFieldLengths.Name);

        builder
            .HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(category => category.LedgerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
