using Domain.Constants;
using Domain.Entities.Goals;
using Domain.Entities.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Goals;

internal sealed class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder
            .ToTable(TableNames.Goals, table => table.HasCheckConstraint(
                CheckConstraints.GoalTargetAmountName,
                CheckConstraints.GoalTargetAmountSql))
            .HasKey(goal => goal.Id);

        builder
            .Property(goal => goal.Name)
            .IsRequired()
            .HasMaxLength(FinancialFieldLengths.Name);

        builder
            .Property(goal => goal.Description)
            .HasMaxLength(FinancialFieldLengths.Description);

        builder
            .Property(goal => goal.TargetAmount)
            .HasPrecision(19, 4);

        builder
            .Property(goal => goal.TargetDate)
            .HasColumnType(ColumnTypes.Date);

        builder
            .HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(goal => goal.LedgerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
