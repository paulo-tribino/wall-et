using Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.Constants;

namespace Persistence.Configurations.Users;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder
            .ToTable(TableNames.Users)
            .HasKey(u => u.Id);

        builder
            .Property(u => u.Name)
            .HasMaxLength(100);

        builder
            .Property(u => u.Username)
            .HasMaxLength(100);

        builder
            .Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(100);

        builder
            .Property(u => u.PasswordHash)
            .HasMaxLength(200);

        builder
            .HasIndex(u => u.Username)
            .HasDatabaseName(UserIndexes.Username)
            .IsUnique()
            .HasFilter(IndexFilters.ActiveUser);

        builder
            .HasIndex(u => u.Email)
            .HasDatabaseName(UserIndexes.Email)
            .IsUnique()
            .HasFilter(IndexFilters.ActiveUser);
    }
}
