using Domain.Entities.Categories;
using Domain.Entities.Goals;
using Domain.Entities.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Goals;

internal sealed class GoalMovementConfiguration : IEntityTypeConfiguration<GoalMovement>
{
    public void Configure(EntityTypeBuilder<GoalMovement> builder)
    {
        builder
            .ToTable(TableNames.GoalMovements)
            .HasKey(movement => movement.Id);

        builder
            .Property(movement => movement.Type)
            .HasConversion<string>()
            .IsRequired();

        builder
            .HasOne<Goal>()
            .WithMany()
            .HasForeignKey(movement => movement.GoalId)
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
