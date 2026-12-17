using Domain.Entities.Categories;
using Domain.Entities.Ledgers;
using Domain.Entities.Transactions;
using Domain.Enums;
using SharedKernel;

namespace Domain.UnitTests.Auditing;

public sealed class AuditableEntityTests
{
    private sealed class AuditedLink : AuditableEntity;

    [Fact]
    public void Audit_RetainsFirstCreationAndDeletion_WhenCalledRepeatedly()
    {
        // Arrange
        var link = new AuditedLink();
        var actorId = Guid.NewGuid();

        link.SetCreated(actorId);
        var createdAt = link.CreatedAt;

        link.SetDeleted(actorId);
        var deletedAt = link.DeletedAt;

        // Act
        link.SetCreated(null);
        link.SetUpdated(actorId);
        link.SetDeleted(null);

        // Assert
        Assert.Equal(createdAt, link.CreatedAt);
        Assert.Equal(deletedAt, link.DeletedAt);
        Assert.Equal(DateTimeKind.Utc, link.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, link.UpdatedAt!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, link.DeletedAt!.Value.Kind);
        Assert.Equal(actorId, link.CreatedBy);
        Assert.Equal(actorId, link.UpdatedBy);
        Assert.Equal(actorId, link.DeletedBy);
    }

    [Fact]
    public void Audit_RecordsUpdatesAndDeletion_ForFinancialEntities()
    {
        // Arrange
        var actorId = Guid.NewGuid();

        var ledger = Ledger.Create(
            "Ledger",
            null,
            "EUR",
            actorId).Value!;

        var transaction = Transaction.Create(
            "Transaction",
            1,
            DateTime.UtcNow,
            actorId).Value!;

        var entities = new Entity[]
        {
            ledger,
            LedgerMember.Create(
                ledger.Id,
                Guid.NewGuid(),
                LedgerRole.Owner,
                actorId).Value!,
            Category.Create(
                "Category",
                ledger.Id,
                actorId).Value!,
            transaction,
            LedgerMovement.Create(
                ledger.Id,
                transaction.Id,
                null,
                MovementType.Inflow,
                actorId).Value!
        };

        // Act
        foreach (var entity in entities)
        {
            entity.SetUpdated(actorId);
            entity.SetDeleted(actorId);
        }

        // Assert
        Assert.All(entities, entity =>
        {
            Assert.Equal(actorId, entity.UpdatedBy);
            Assert.Equal(actorId, entity.DeletedBy);
            Assert.Equal(DateTimeKind.Utc, entity.UpdatedAt!.Value.Kind);
            Assert.Equal(DateTimeKind.Utc, entity.DeletedAt!.Value.Kind);
        });
    }
}
